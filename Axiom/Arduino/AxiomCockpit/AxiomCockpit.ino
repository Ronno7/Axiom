// Axiom cockpit controller firmware for Arduino Uno on a Gravity IO shield. Wiring and protocol: ../README.md.
// Sends one packet every 20 ms:   AX,<x>,<y>,<throttle>,<fire>,<menu>,<twist>,<emp>,<arm>,<lock>,<ribbon>*HH
// Accepts buzzer commands:        BZ,<hz>,<ms>[,<hz>,<ms> ...]*HH   up to four notes as one figure; hz 1 rests
// Accepts LCD rows:               LT,<row>,<text>*HH
// Accepts rumble:                 RM,<level 0-255>,<ms>*HH   ms = 0 sets the steady level; ms > 0 is a pulse
// Accepts the EMP dome's lamp:    LA,<0 off | 1 on | 2 blink>*HH
// Accepts the panel lights:       LI,<16 codes>*HH   . off, C Cyan, L Light, E Ember, R Red, one per module in wiring order
// Accepts the idle hand-over:     AT,<0 | 1>*HH   the cockpit isn't flying: it plays its own lights; 1 = its own LCD too
// HH is the XOR of every character before '*', as two hex digits.
//
// The steady rumble stops RUMBLE_HOLD_MS after the last RM command, so the game resends it while it runs and
// a crashed or closed game never leaves the motor on. The lights show the game's LI frames while it flies, and the
// cockpit's own idle pattern otherwise (no game, or the game sent AT). While idle:
//   hold MENU and tap LOCK   next light pattern: PULSE, SCAN, RAINBOW, DUEL, STEADY, OFF (kept across power cycles)
//   hold MENU and press EMP  the showcase: a ten-second systems check of every light, the buzzer, rumble and dome
//   EMP alone (game closed)  the EMP light show; holding it runs the motor

#include <Wire.h>
#include <EEPROM.h>
#include <Adafruit_NeoPixel.h>  // Library Manager: "Adafruit NeoPixel"

// ---- Pins (Gravity shield rows). Nothing in Unity depends on them. ----
const uint8_t PIN_JOY_X  = A0;   // stick left-right, right = high
const uint8_t PIN_JOY_Y  = A1;   // stick forward-back, forward = high
const uint8_t PIN_TWIST  = A2;   // stick twist, clockwise = high
const uint8_t PIN_THROTTLE = A3; // 100 mm fader's wiper, its ends on 5 V and GND; away from you = high
const bool THROTTLE_REVERSED = true;  // this cockpit's fader has its 5 V end toward the pilot
// The cockpit calibrates itself, so the game's defaults fit any PC: the fader read 29-992 at its stops (Dec 3), so
// 45-985 is stretched to the full 0-1023 and both stops are reachable through the noise. The stick (0-1020, rest
// 505/510) and twist (0-1021, rest 505) already span the range, and the game's deadzones take their small offsets.
const int THROTTLE_LOW = 45, THROTTLE_HIGH = 985;
const int TOUCH_COUNTS = 40;     // a smoothed axis must move this far to count as a touch (rest spikes reach ~39)
const uint8_t PIN_FIRE   = 2;    // stick top button to GND
const uint8_t PIN_EMP    = 3;    // 60 mm dome, NO to GND
const uint8_t PIN_MENU   = 4;    // 30 mm button, NO to GND
const uint8_t PIN_LIGHTS = 6;    // WS2812B string DIN, through 330 Ohm
const uint8_t PIN_RUMBLE = 5;   // DFR0440 vibration module (PWM; Timer0, so beep() on Timer2 doesn't disturb it)
const uint8_t PIN_ARM    = 7;    // MASTER ARM: +5 V when armed, 10 kOhm pull-down when safe
// DFR0032 passive buzzer, on D10 since Dec 3: Timer1 drives the pin in hardware, so a light refresh (interrupts off
// ~0.5 ms) can't click the tone. On D8 (false) Timer2's interrupts switch it instead.
const bool BUZZER_ON_D10 = true;
const uint8_t PIN_BUZZER = BUZZER_ON_D10 ? 10 : 8;
const uint8_t PIN_LOCK   = 11;   // missile button, COM to GND and NO to D11
const uint8_t PIN_RIBBON = 9;    // light ribbon button, COM to GND and NO to D9
const uint8_t PIN_LAMP   = 12;   // EMP dome's lamp (12 V part with its own resistor: a few mA at 5 V)

// ---- Timing ----
const unsigned long SEND_INTERVAL_MS  = 20;     // 50 packets per second
const unsigned long DEBOUNCE_MS       = 15;
const unsigned long GAME_SILENCE_MS   = 3000;   // no commands for this long -> standby screen and idle lights
const unsigned long RUMBLE_HOLD_MS    = 1500;   // steady rumble lasts this long after the last RM
const unsigned long STANDBY_FRAME_MS  = 150;    // the LCD's spinning octahedron
const unsigned long READOUT_MS        = 3000;   // touching a control shows the live readout this long
const unsigned long NAME_MS           = 1500;   // a new light pattern's name stays on the LCD this long
const uint8_t LCD_CELLS_PER_LOOP      = 4;      // redraw budget, so the display never stalls input
const uint8_t SELF_TEST_RUMBLE        = 180;    // standby: holding EMP runs the motor at this level
const uint8_t LIGHT_COUNT             = 16;     // the panel's modules: throttle bar 1-8, ARM LOCK MISSILE PROX EMP, shield
const uint8_t LIGHT_BRIGHTNESS        = 51;     // 20 % cap: keeps 16 lights inside the USB power budget
const uint16_t LIGHT_BUDGET_MA        = 180;    // frames estimated above this are dimmed (USB power budget)
const unsigned long EMP_CHARGE_MS     = 200;    // EMP light show: charge, blast, afterglow
const unsigned long EMP_BLAST_MS      = 1000;
const unsigned long EMP_SHOW_MS       = 2200;

// ---- Buzzer voice: every note starts at VOICE_PEAK % duty and decays to VOICE_TAIL %, a plucked chip blip rather
// than a flat buzz. Duty is loudness and timbre at once: 50 % is full, 25 % the classic chip pulse, 12 % thin, and
// below that mostly harsh overtones (the old fixed 10 % was quiet and harsh together). The buzzer is loudest around
// 2.5-3 kHz and quiet below 1.5 kHz, so the cockpit's own sounds sit between C6 and E7. VOICE_PEAK 0 mutes it.
const uint8_t VOICE_PEAK = 30;
const uint8_t VOICE_TAIL = 6;
// The game's volume (BV, 0-100 %) scales the voice: 60 % is the tuned 30/6 above, 100 % peaks at 50 %, the loudest duty.
uint8_t voicePeak = VOICE_PEAK, voiceTail = VOICE_TAIL;

// ---- Panel layout (wiring order) and palette ----
const uint8_t BAR = 0, BAR_LIGHTS = 8, WARN = 8, WARN_LIGHTS = 5, SHIELD = 13, SHIELD_LIGHTS = 3;
const uint32_t CYAN = 0x6FC3DF, LIGHT = 0xE6FFFF, EMBER = 0xFF410D, RED = 0xFF0000;
// ARM, LOCK, MISSILE, PROX, EMP: the colours the game lights them in.
const uint32_t WARN_COLOURS[WARN_LIGHTS] = { CYAN, EMBER, RED, EMBER, CYAN };
const char WARN_NAMES[WARN_LIGHTS][8] PROGMEM = { "ARM", "LOCK", "MISSILE", "PROX", "EMP" };

// Sound effects: notes of { hz, ms }, ending at { 0, 0 }; a hz of 1 is a rest.
struct Note { uint16_t hz, ms; };
Note gameFigure[5];              // the game's last BZ figure, up to four notes and the end mark
const Note SFX_POWER_ON[]    PROGMEM = { { 1047, 60 }, { 1568, 60 }, { 2093, 140 }, { 0, 0 } };   // C6 G6 C7
const Note SFX_CLICK[]       PROGMEM = { { 2637, 10 }, { 0, 0 } };                                // E7 tick
const Note SFX_ARM_UP[]      PROGMEM = { { 2093, 45 }, { 3136, 90 }, { 0, 0 } };                  // C7 to G7
const Note SFX_ARM_DOWN[]    PROGMEM = { { 3136, 45 }, { 2093, 90 }, { 0, 0 } };                  // G7 to C7
const Note SFX_SELECT[]      PROGMEM = { { 2093, 30 }, { 2637, 30 }, { 3136, 60 }, { 0, 0 } };    // C7 E7 G7
const Note SFX_LIGHTS_OFF[]  PROGMEM = { { 3136, 30 }, { 2637, 30 }, { 2093, 30 }, { 1568, 80 }, { 0, 0 } };  // down
const Note SFX_WARN_CYAN[]   PROGMEM = { { 2093, 35 }, { 3136, 70 }, { 0, 0 } };                  // C7 to G7
const Note SFX_WARN_EMBER[]  PROGMEM = { { 1760, 45 }, { 1397, 45 }, { 1760, 70 }, { 0, 0 } };    // A6 F6 A6
const Note SFX_SHIELD_CELL[] PROGMEM = { { 1568, 30 }, { 1976, 30 }, { 2349, 30 }, { 3136, 80 }, { 0, 0 } };  // G6 B6 D7 G7
const Note SFX_CHIME[]       PROGMEM = { { 1976, 70 }, { 2637, 420 }, { 0, 0 } };                 // B6 to E7, the coin

// ---- LCD glyphs (CGRAM slots 0-7). The game refers to them by slot; keep the order. ----
const uint8_t GLYPHS[8][8] = {
  { 0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x10, 0x10 },  // 0 bar, 1 column
  { 0x18, 0x18, 0x18, 0x18, 0x18, 0x18, 0x18, 0x18 },  // 1 bar, 2 columns
  { 0x1C, 0x1C, 0x1C, 0x1C, 0x1C, 0x1C, 0x1C, 0x1C },  // 2 bar, 3 columns
  { 0x1E, 0x1E, 0x1E, 0x1E, 0x1E, 0x1E, 0x1E, 0x1E },  // 3 bar, 4 columns
  { 0x1F, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x1F },  // 4 recommended band (rails)
  { 0x1F, 0x1F, 0x1F, 0x1F, 0x0E, 0x04, 0x00, 0x00 },  // 5 shield segment
  { 0x1F, 0x11, 0x11, 0x11, 0x0A, 0x04, 0x00, 0x00 },  // 6 shield segment, lost
  { 0x04, 0x0E, 0x15, 0x15, 0x15, 0x0E, 0x04, 0x00 },  // 7 octahedron (spins while the cockpit is idle)
};
// The spin for slot 7: the front vertex swings right, turns away, returns from the left.
const uint8_t SPIN[4][8] = {
  { 0x04, 0x0E, 0x15, 0x15, 0x15, 0x0E, 0x04, 0x00 },
  { 0x04, 0x0E, 0x13, 0x13, 0x13, 0x0E, 0x04, 0x00 },
  { 0x04, 0x0A, 0x11, 0x11, 0x11, 0x0A, 0x04, 0x00 },
  { 0x04, 0x0E, 0x19, 0x19, 0x19, 0x0E, 0x04, 0x00 },
};

void lcdTextP(uint8_t row, const char *text);  // text in flash

struct Button {
  uint8_t pin;
  bool activeLow;       // true: wired to GND with the internal pull-up
  bool stable;          // debounced state, true = pressed / armed
  bool lastRaw;
  unsigned long changedAt;
  bool pressed;         // went down in this pass
  bool released;        // went up in this pass
};

Button fireButton = { PIN_FIRE, true, false, false, 0, false, false };
Button empButton  = { PIN_EMP,  true, false, false, 0, false, false };
Button menuButton = { PIN_MENU, true, false, false, 0, false, false };
Button lockButton = { PIN_LOCK, true, false, false, 0, false, false };
Button ribbonButton = { PIN_RIBBON, true, false, false, 0, false, false };
Button armSwitch  = { PIN_ARM,  false, false, false, 0, false, false };
Button *const buttons[] = { &fireButton, &empButton, &menuButton, &armSwitch, &lockButton, &ribbonButton };
const uint8_t BUTTON_COUNT = sizeof(buttons) / sizeof(buttons[0]);

Adafruit_NeoPixel lights(LIGHT_COUNT, PIN_LIGHTS, NEO_GRB + NEO_KHZ800);

unsigned long lastSend = 0;
unsigned long lastCommand = 0;   // any valid command from the game
bool gameActive = false;
bool attract = false;            // the game sent AT: it's linked, but the cockpit isn't flying
bool attractLcd = false;         // ... and it has nothing for the LCD either
char command[48];  // an LT row with every cell escaped is 40 characters
uint8_t commandLength = 0;

// Rumble: a steady level the game keeps alive, and short pulses on top of it.
uint8_t rumbleSteady = 0, rumblePulse = 0, rumbleShown = 0;
unsigned long rumbleSteadyAt = 0, rumblePulseUntil = 0;
uint8_t lampMode = 0;            // set by LA while the game flies; idle keeps the lamp lit
char gameLights[LIGHT_COUNT + 1] = "................";  // set by LI while the game flies
bool gameLightsChanged = false;
unsigned long empShowAt = 0;     // EMP light show start; 0 = not running
unsigned long showcaseAt = 0;    // showcase start; 0 = not running
uint8_t showcaseStep = 0;        // showcase events already played

// Idle light patterns, cycled with MENU + LOCK and kept in EEPROM.
enum Pattern : uint8_t { PULSE, SCAN, RAINBOW, DUEL, STEADY, DARK, PATTERN_COUNT };
const char PATTERN_NAMES[PATTERN_COUNT][8] PROGMEM = { "PULSE", "SCAN", "RAINBOW", "DUEL", "STEADY", "OFF" };
const uint8_t EEPROM_MAGIC = 0xA7, EEPROM_PATTERN = 1;
uint8_t pattern = PULSE;
uint8_t glow[LIGHT_COUNT];       // per-module level for the patterns that fade (SCAN; the jet in DUEL)
uint8_t glowB[LIGHT_COUNT];      // the Program's trail in DUEL

// LCD state. lcdWant is what should be on screen; lcdShown is what the LCD has; gameLcd is the game's latest rows.
uint8_t lcdAddress = 0;          // 0 = no display found
uint8_t lcdWant[2][16], lcdShown[2][16], gameLcd[2][16];
uint8_t lcdCursorRow = 255, lcdCursorCol = 0;  // where the next data write lands; 255 = unknown
unsigned long lastSpinFrame = 0;
uint8_t spinFrame = 0;
bool spinning = false;
unsigned long readoutUntil = 0;  // live readout of every input while the cockpit is idle
unsigned long nameUntil = 0;     // the new light pattern's name

void setup() {
  pinMode(PIN_FIRE, INPUT_PULLUP);
  pinMode(PIN_EMP, INPUT_PULLUP);
  pinMode(PIN_MENU, INPUT_PULLUP);
  pinMode(PIN_LOCK, INPUT_PULLUP);
  pinMode(PIN_RIBBON, INPUT_PULLUP);
  pinMode(PIN_ARM, INPUT);         // external 10 kOhm pull-down
  pinMode(PIN_RUMBLE, OUTPUT);
  pinMode(PIN_LAMP, OUTPUT);
  pinMode(PIN_BUZZER, OUTPUT);
  analogWrite(PIN_RUMBLE, 0);
  if (EEPROM.read(0) == EEPROM_MAGIC && EEPROM.read(EEPROM_PATTERN) < PATTERN_COUNT) pattern = EEPROM.read(EEPROM_PATTERN);
  lights.begin();
  lights.setBrightness(LIGHT_BRIGHTNESS);
  lights.show();                   // all off
  Serial.begin(115200);
  lcdBegin();
  memset(gameLcd, ' ', sizeof(gameLcd));
  play(SFX_POWER_ON);
}

// One timestamp per pass: commands and the idle effects are stamped with the same `now` the timeouts compare
// against, so an elapsed time can never be negative (an unsigned underflow would read as a long silence).
void loop() {
  unsigned long now = millis();
  for (Button *b : buttons) updateButton(*b, now);

  readCommands(now);
  gameActive = lastCommand != 0 && now - lastCommand <= GAME_SILENCE_MS;
  bool idle = !gameActive || attract;
  if (idle) idleControls(now);
  else if (showcaseAt) endShowcase();       // the game took the cockpit to fly
  if (!gameActive) selfTest(now);
  if (showcaseAt) {
    rumblePulse = showcaseRumble(now);
    rumblePulseUntil = now + 50;
  }
  updateVoice(now);

  if (now - lastSend >= SEND_INTERVAL_MS) {
    lastSend = now;
    updateLights(now, idle);
    sendPacket();
  }
  updateRumble(now);
  bool lampOn = idle || lampMode == 1 || (lampMode == 2 && now % 500 < 250);
  if (empShowAt) lampOn = now - empShowAt < EMP_CHARGE_MS && now % 40 < 20;  // flickers, then out until recharged
  if (showcaseAt) lampOn = showcaseLamp(now - showcaseAt);
  digitalWrite(PIN_LAMP, lampOn ? HIGH : LOW);
  updateLcd(now, idle);
}

// A change must hold for DEBOUNCE_MS before it counts, which removes contact bounce.
void updateButton(Button &b, unsigned long now) {
  b.pressed = b.released = false;
  bool raw = (digitalRead(b.pin) == LOW) == b.activeLow;
  if (raw != b.lastRaw) {
    b.lastRaw = raw;
    b.changedAt = now;
  } else if (raw != b.stable && now - b.changedAt >= DEBOUNCE_MS) {
    b.stable = raw;
    b.pressed = raw;
    b.released = !raw;
  }
}

uint8_t checksum(const char *body) {
  uint8_t sum = 0;
  while (*body) sum ^= (uint8_t)*body++;
  return sum;
}

int readThrottle() {
  int raw = analogRead(PIN_THROTTLE);
  if (THROTTLE_REVERSED) raw = 1023 - raw;
  return constrain(map(raw, THROTTLE_LOW, THROTTLE_HIGH, 0, 1023), 0, 1023);
}

void sendPacket() {
  char body[48];
  snprintf_P(body, sizeof(body), PSTR("AX,%d,%d,%d,%d,%d,%d,%d,%d,%d,%d"),
           analogRead(PIN_JOY_X), analogRead(PIN_JOY_Y), readThrottle(),
           fireButton.stable ? 1 : 0, menuButton.stable ? 1 : 0,
           analogRead(PIN_TWIST), empButton.stable ? 1 : 0, armSwitch.stable ? 1 : 0,
           lockButton.stable ? 1 : 0, ribbonButton.stable ? 1 : 0);
  char frame[56];
  snprintf_P(frame, sizeof(frame), PSTR("%s*%02X"), body, checksum(body));
  Serial.println(frame);
}

// Collects characters up to a newline, then handles one command.
void readCommands(unsigned long now) {
  while (Serial.available() > 0) {
    char c = (char)Serial.read();
    if (c == '\r') continue;
    if (c != '\n') {
      if (commandLength < sizeof(command) - 1) command[commandLength++] = c;
      continue;
    }
    command[commandLength] = '\0';
    handleCommand(command, now);
    commandLength = 0;
  }
}

void handleCommand(char *line, unsigned long now) {
  char *star = strrchr(line, '*');
  if (star == NULL) return;
  *star = '\0';
  unsigned int expected = 0;
  if (sscanf(star + 1, "%2X", &expected) != 1 || checksum(line) != expected) return;
  unsigned int a = 0, b = 0;
  if (strncmp_P(line, PSTR("BZ,"), 3) == 0) {
    unsigned int v[8];
    int n = sscanf_P(line, PSTR("BZ,%u,%u,%u,%u,%u,%u,%u,%u"), &v[0], &v[1], &v[2], &v[3], &v[4], &v[5], &v[6], &v[7]);
    if (n < 2 || n % 2) return;
    uint8_t count = 0;
    for (uint8_t i = 0; i + 1 < n; i += 2) {
      if ((v[i] < 31 && v[i] != 1) || v[i + 1] == 0 || v[i + 1] > 2000) return;  // a hz of 1 is a rest
      gameFigure[count].hz = v[i];
      gameFigure[count].ms = v[i + 1];
      count++;
    }
    gameFigure[count].hz = gameFigure[count].ms = 0;
    if (!showcaseAt) playFigure(gameFigure, false);
  } else if (sscanf_P(line, PSTR("BV,%u"), &a) == 1) {
    if (a > 100) return;
    voicePeak = (uint8_t)((50UL * a + 50) / 100);
    voiceTail = voicePeak / 5;
  } else if (sscanf_P(line, PSTR("RM,%u,%u"), &a, &b) == 2) {
    if (a > 255 || b > 2000) return;
    if (b == 0) {
      rumbleSteady = a;
      rumbleSteadyAt = now;
    } else {
      rumblePulse = a;
      rumblePulseUntil = now + b;
    }
  } else if (sscanf_P(line, PSTR("LA,%u"), &a) == 1) {
    if (a > 2) return;
    lampMode = a;
  } else if (sscanf_P(line, PSTR("AT,%u"), &a) == 1) {
    if (a > 1) return;
    attract = true;
    attractLcd = a == 1;
  } else if (strncmp(line, "LT,", 3) == 0) {
    handleLcdRow(line + 3);
  } else if (strncmp(line, "LI,", 3) == 0) {
    if (strlen(line + 3) != LIGHT_COUNT) return;
    attract = false;                // the game flies the cockpit again
    if (strcmp(gameLights, line + 3) != 0) {
      strcpy(gameLights, line + 3);
      gameLightsChanged = true;
    }
  } else {
    return;
  }
  lastCommand = now;
}

// ---- Idle: combos, the self test, the showcase ----

// While idle: MENU + LOCK cycles the light pattern, MENU + EMP starts the showcase, any other press ends a
// running showcase, and touching any control shows the live readout on the cockpit's own LCD screen.
void idleControls(unsigned long now) {
  // Every 20 ms each axis is smoothed (an eighth of each new reading, in 1/16 counts, about 160 ms) before it is
  // compared with where it last rested, so a noisy sample or a short disturbance can't count as a touch.
  static int32_t smooth[4];
  static int16_t rest[4];
  static bool started = false;
  static unsigned long sampledAt = 0;
  bool touched = false;
  if (!started || now - sampledAt >= SEND_INTERVAL_MS) {
    sampledAt = now;
    int raw[4] = { analogRead(PIN_JOY_X), analogRead(PIN_JOY_Y), analogRead(PIN_TWIST), readThrottle() };
    for (uint8_t i = 0; i < 4; i++) {
      if (!started) { smooth[i] = raw[i] * 16L; rest[i] = raw[i]; continue; }
      smooth[i] += (raw[i] * 16L - smooth[i]) / 8;
      int16_t level = smooth[i] / 16;
      if (abs(level - rest[i]) > TOUCH_COUNTS) {
        touched = true;
        rest[i] = level;
      }
    }
    started = true;
  }
  for (Button *b : buttons) if (b->pressed || b->released) touched = true;
  if (touched) readoutUntil = now + READOUT_MS;

  if (showcaseAt) {
    bool other = fireButton.pressed || lockButton.pressed || ribbonButton.pressed || empButton.pressed;
    if (other && now - showcaseAt > 600) endShowcase();
    return;
  }
  if (menuButton.stable && lockButton.pressed) {
    pattern = (pattern + 1) % PATTERN_COUNT;
    EEPROM.update(0, EEPROM_MAGIC);
    EEPROM.update(EEPROM_PATTERN, pattern);
    memset(glow, 0, sizeof(glow));
    memset(glowB, 0, sizeof(glowB));
    nameUntil = now + NAME_MS;
    play(pattern == DARK ? SFX_LIGHTS_OFF : SFX_SELECT);
  } else if (menuButton.stable && empButton.pressed) {
    empShowAt = 0;
    showcaseAt = now;
    showcaseStep = 0;
    nameUntil = 0;
  }
}

// Without the game: presses blip, MASTER ARM chirps up or down, EMP alone fires the light show, holding EMP runs
// the motor. The game's own rumble always wins, because this only runs while the game is silent.
void selfTest(unsigned long now) {
  if (!showcaseAt) {
    if (armSwitch.pressed) play(SFX_ARM_UP);
    else if (armSwitch.released) play(SFX_ARM_DOWN);
    else if (empButton.pressed && !menuButton.stable) {
      empShowAt = now;
    } else if (fireButton.pressed || lockButton.pressed || ribbonButton.pressed) {
      if (!menuButton.stable) play(SFX_CLICK);
    }
  }
  if (showcaseAt) return;  // the showcase drives the motor itself (loop)
  rumblePulse = max(empButton.stable ? SELF_TEST_RUMBLE : 0, empShowRumble(now));
  rumblePulseUntil = now + 50;
}

// The EMP show's rumble: builds during the charge, full during the blast, then fades.
uint8_t empShowRumble(unsigned long now) {
  if (!empShowAt) return 0;
  unsigned long t = now - empShowAt;
  if (t < EMP_CHARGE_MS) return t;
  if (t < 700) return 255;
  if (t < 1200) return 255 - (t - 700) / 2;
  return 0;
}

// ---- The showcase: a systems check, about ten seconds ----
//   0.0 s  THROTTLE  the bar climbs one module at a time on a rising arpeggio
//   2.2 s  ARM LOCK MISSILE PROX EMP come on one by one, each named on the LCD with a chirp
//   4.6 s  SHIELD    the three cells charge, a rising sweep and a rumble each
//   6.2 s  EMP       the dome flickers as the pitch climbs, then the white front races across with a boom
//   8.6 s  every light breathes once to a two-note chime, the LCD reads A X I O M / READY
const unsigned long SC_BAR = 0, SC_BAR_STEP = 250, SC_WARN = 2200, SC_WARN_STEP = 450, SC_SHIELD = 4600,
                    SC_SHIELD_STEP = 500, SC_EMP = 6200, SC_BLAST = 6600, SC_GLOW = 7400, SC_BREATH = 8600,
                    SC_END = 10000;

void endShowcase() {
  showcaseAt = 0;
  rumblePulse = 0;
  stopVoice();
  memset(glow, 0, sizeof(glow));
}

bool showcaseLamp(unsigned long t) {
  if (t >= SC_EMP && t < SC_BLAST) return random(3) != 0;  // the dome charges
  return t < SC_EMP || t >= SC_BREATH;
}

uint8_t showcaseRumble(unsigned long now) {
  if (!showcaseAt) return 0;
  unsigned long t = now - showcaseAt;
  for (uint8_t c = 0; c < SHIELD_LIGHTS; c++) {
    unsigned long full = SC_SHIELD + c * SC_SHIELD_STEP + 380;
    if (t >= full && t < full + 120) return 150;
  }
  if (t >= SC_EMP && t < SC_BLAST) return (t - SC_EMP) * 160 / (SC_BLAST - SC_EMP);
  if (t >= SC_BLAST && t < SC_BLAST + 500) return 255;
  if (t >= SC_BLAST + 500 && t < SC_GLOW + 300) return 255 - (t - SC_BLAST - 500) * 255 / (SC_GLOW + 300 - SC_BLAST - 500);
  return 0;
}

// Sounds fire once each as the timeline passes them; showcaseStep counts the ones already played.
void showcaseSounds(unsigned long t) {
  static const uint16_t ARPEGGIO[BAR_LIGHTS] = { 1047, 1175, 1319, 1568, 1760, 2093, 2349, 2637 };  // C6 to E7
  uint8_t step = 0;
  for (uint8_t i = 0; i < BAR_LIGHTS; i++, step++)
    if (showcaseStep == step && t >= SC_BAR + i * SC_BAR_STEP) { note(ARPEGGIO[i], 110); showcaseStep++; return; }
  for (uint8_t i = 0; i < WARN_LIGHTS; i++, step++)
    if (showcaseStep == step && t >= SC_WARN + i * SC_WARN_STEP) {
      play(WARN_COLOURS[i] == CYAN ? SFX_WARN_CYAN : SFX_WARN_EMBER);
      showcaseStep++;
      return;
    }
  for (uint8_t c = 0; c < SHIELD_LIGHTS; c++, step++)
    if (showcaseStep == step && t >= SC_SHIELD + c * SC_SHIELD_STEP) { play(SFX_SHIELD_CELL); showcaseStep++; return; }
  if (showcaseStep == step && t >= SC_EMP) { showcaseStep++; return; }  // the charge's sweep runs in drawShowcase
  step++;
  if (showcaseStep == step && t >= SC_BLAST) { showcaseStep++; return; }  // the boom is noise (drawShowcase)
  step++;
  if (showcaseStep == step && t >= SC_BREATH + 100) { play(SFX_CHIME); showcaseStep++; return; }
}

void drawShowcase(unsigned long t) {
  if (t >= SC_EMP && t < SC_BLAST && voiceIdle()) note(800 + (t - SC_EMP) * 5, 25);  // the charge climbs
  if (t >= SC_BLAST && t < SC_BLAST + 400 && voiceIdle()) boom(t - SC_BLAST);
  if (t >= SC_GLOW && t < SC_BREATH && random(5) == 0 && voiceIdle()) note(2400 + random(1800), 4);  // crackles
  showcaseSounds(t);
  if (t < SC_BLAST) {
    for (uint8_t i = 0; i < BAR_LIGHTS; i++)
      if (t >= SC_BAR + i * SC_BAR_STEP) setLevel(BAR + i, i == BAR_LIGHTS - 1 ? LIGHT : CYAN, 200);
    for (uint8_t i = 0; i < WARN_LIGHTS; i++)
      if (t >= SC_WARN + i * SC_WARN_STEP) setLevel(WARN + i, WARN_COLOURS[i], 200);
    for (uint8_t c = 0; c < SHIELD_LIGHTS; c++) {
      unsigned long from = SC_SHIELD + c * SC_SHIELD_STEP;
      if (t >= from) setLevel(SHIELD + c, CYAN, min(255UL, 40 + (t - from) * 215 / 380));
    }
    if (t >= SC_EMP) {  // everything trembles while the dome charges
      for (uint8_t i = 0; i < LIGHT_COUNT; i++) if (random(4) == 0) setLevel(i, LIGHT, 120);
    }
  } else if (t < SC_GLOW) {  // the blast: a white front with a blue wake, a violet trail behind
    int16_t front = (t - SC_BLAST) * (LIGHT_COUNT + 6L) / (SC_GLOW - SC_BLAST);
    for (int16_t i = 0; i < LIGHT_COUNT && i <= front; i++) {
      int16_t d = front - i;
      if (d == 0) lights.setPixelColor(i, 255, 255, 255);
      else if (d < 6) lights.setPixelColor(i, 0, 160 - d * 25, 255 - d * 30);
      else lights.setPixelColor(i, 20, 0, 40);
    }
  } else if (t < SC_BREATH) {  // afterglow: blue-white sparks
    uint8_t fade = 255 - (t - SC_GLOW) * 255 / (SC_BREATH - SC_GLOW);
    for (uint8_t i = 0; i < LIGHT_COUNT; i++) if (random(5) == 0) lights.setPixelColor(i, fade / 2, fade / 2, fade);
  } else {  // one breath of every light
    float x = (float)(t - SC_BREATH) / (SC_END - SC_BREATH);
    uint8_t level = (uint8_t)(220 * sin(x * PI));
    for (uint8_t i = 0; i < LIGHT_COUNT; i++)
      setLevel(i, i >= WARN && i < WARN + WARN_LIGHTS ? WARN_COLOURS[i - WARN] : CYAN, level);
  }
}

void showcaseScreen(unsigned long t) {
  if (t < SC_WARN) {
    lcdTextP(0, PSTR(" SYSTEMS CHECK"));
    char row[17];
    strcpy_P(row, PSTR("THROTTLE        "));
    for (uint8_t i = 0; i < BAR_LIGHTS; i++) if (t >= SC_BAR + i * SC_BAR_STEP) row[8 + i] = 0xFF;
    lcdRaw(1, (const uint8_t *)row);
  } else if (t < SC_SHIELD) {
    uint8_t i = min((t - SC_WARN) / SC_WARN_STEP, WARN_LIGHTS - 1UL);
    lcdTextP(0, PSTR(" SYSTEMS CHECK"));
    char row[17];
    snprintf_P(row, sizeof(row), PSTR("%-12S  OK"), WARN_NAMES[i]);
    lcdText(1, row);
  } else if (t < SC_EMP) {
    lcdTextP(0, PSTR(" SYSTEMS CHECK"));
    uint8_t row[16];
    memcpy_P(row, PSTR("SHIELD          "), 16);
    for (uint8_t c = 0; c < SHIELD_LIGHTS; c++) row[13 + c] = t >= SC_SHIELD + c * SC_SHIELD_STEP ? 5 : 6;
    lcdRaw(1, row);
  } else if (t < SC_BREATH) {
    lcdTextP(0, PSTR(" SYSTEMS CHECK"));
    lcdTextP(1, t < SC_BLAST ? PSTR("EMP     CHARGING") : PSTR("EMP    DISCHARGE"));
  } else {
    titleRow();
    lcdTextP(1, PSTR("     READY"));
  }
}

// ---- Lights ----
// While the game flies: its LI frame (dark until the first one). Otherwise the EMP show, the showcase or the idle
// pattern. Runs just before an AX packet: show() blocks interrupts for ~30 us per module, so it should never
// overlap the game's commands (the game resends its LCD rows every second, which heals a row lost to it).
void updateLights(unsigned long now, bool idle) {
  static bool wasGame = false;
  if (empShowAt && (!idle || now - empShowAt >= EMP_SHOW_MS)) empShowAt = 0;
  if (showcaseAt && now - showcaseAt >= SC_END) endShowcase();
  if (!idle) {
    if (!wasGame) gameLightsChanged = true;  // the idle pattern gives way to the game's frame at once
    wasGame = true;
    if (!gameLightsChanged) return;
    lights.clear();
    drawGameLights();
  } else {
    if (wasGame) memset(gameLights, '.', LIGHT_COUNT);  // the next flight begins dark until the game's first frame
    wasGame = false;
    lights.clear();
    if (showcaseAt) drawShowcase(now - showcaseAt);
    else if (empShowAt) drawEmpShow(now - empShowAt);
    else if (!BUZZER_ON_D10 && !voiceIdle()) return;  // hold the frame: a refresh would click the blip (D8)
    else drawPattern(now);
  }
  limitLightPower();
  lights.show();
}

// The game's frame in the palette's colours (Cyan 6FC3DF, Light E6FFFF, Ember FF410D) and MISSILE's red; unknown
// codes stay dark.
void drawGameLights() {
  gameLightsChanged = false;
  for (uint8_t i = 0; i < LIGHT_COUNT; i++) {
    switch (gameLights[i]) {
      case 'C': lights.setPixelColor(i, CYAN); break;
      case 'L': lights.setPixelColor(i, LIGHT); break;
      case 'E': lights.setPixelColor(i, EMBER); break;
      case 'R': lights.setPixelColor(i, RED); break;
    }
  }
}

// colour scaled by level (0-255).
void setLevel(uint8_t i, uint32_t colour, uint8_t level) {
  lights.setPixelColor(i, (uint8_t)((colour >> 16) * level / 255), (uint8_t)(((colour >> 8) & 0xFF) * level / 255),
                       (uint8_t)((colour & 0xFF) * level / 255));
}

// A soft 0-255 wave of the given period, offset by phase (0-255 of a period).
uint8_t wave(unsigned long now, unsigned long period, uint8_t phase) {
  float x = (float)((now + period * phase / 256) % period) / period;
  return (uint8_t)(127.5f - 127.5f * cos(x * 2 * PI));
}

// The idle patterns, in the palette:
//   PULSE    a slow cyan swell climbs the throttle bar; the warning lights breathe low; the shield cells in turn
//   SCAN     a cyan scanner sweeps the bar with a fading tail; the warning lights take turns
//   RAINBOW  the whole spectrum spun round the panel, its speed swinging from fast one way to fast the other, its
//            brightness surging
//   DUEL     a cyan jet chases an orange Program round the panel, each trailing a fading ribbon; the jet is a little
//            faster, and when it catches the Program the panel flashes white as it derezzes, and a new one appears
//            across the panel
//   STEADY   every module lit at rest, which also shows that each one works
//   OFF      dark
void drawPattern(unsigned long now) {
  switch (pattern) {
    case PULSE: {
      float pos = (float)(now % 2600) / 2600 * (BAR_LIGHTS + 4) - 2;
      for (uint8_t i = 0; i < BAR_LIGHTS; i++) {
        float d = fabs(i - pos);
        setLevel(BAR + i, CYAN, d < 2.2f ? 22 + (uint8_t)(200 * (1 - d / 2.2f)) : 22);
      }
      for (uint8_t i = 0; i < WARN_LIGHTS; i++) setLevel(WARN + i, WARN_COLOURS[i], 20 + wave(now, 4200, 0) / 5);
      for (uint8_t c = 0; c < SHIELD_LIGHTS; c++) setLevel(SHIELD + c, CYAN, 30 + wave(now, 3000, c * 60) / 2);
      break;
    }
    case SCAN: {
      unsigned long phase = now % 1800;
      uint8_t head = phase < 900 ? phase * BAR_LIGHTS / 900 : (1799 - phase) * BAR_LIGHTS / 900;
      for (uint8_t i = 0; i < BAR_LIGHTS; i++) glow[i] = glow[i] * 7 / 10;
      glow[min(head, BAR_LIGHTS - 1)] = 255;
      for (uint8_t i = 0; i < BAR_LIGHTS; i++) setLevel(BAR + i, glow[i] > 230 ? LIGHT : CYAN, glow[i]);
      uint8_t turn = (now / 450) % WARN_LIGHTS;
      for (uint8_t i = 0; i < WARN_LIGHTS; i++) setLevel(WARN + i, WARN_COLOURS[i], i == turn ? 160 : 12);
      for (uint8_t c = 0; c < SHIELD_LIGHTS; c++) setLevel(SHIELD + c, CYAN, 60);
      break;
    }
    case RAINBOW: {
      static uint16_t hue = 0;
      static unsigned long last = 0;
      unsigned long dt = min(now - last, 50UL);
      last = now;
      int16_t spin = (int16_t)wave(now, 7000, 0) - 128;          // -128 to 127: fast back, still, fast forward
      hue += (int16_t)(spin * (int32_t)dt * 3 / 2);
      uint8_t surge = 150 + wave(now, 900, 0) * 105 / 255;
      for (uint8_t i = 0; i < LIGHT_COUNT; i++)
        lights.setPixelColor(i, lights.gamma32(lights.ColorHSV(hue + i * (65536UL / LIGHT_COUNT), 255, surge)));
      break;
    }
    case DUEL: {
      // Positions round the 16-module ring in 1/256 of a module; the jet runs a module per 62 ms, the Program per 74.
      const uint16_t RING = LIGHT_COUNT * 256;
      static uint16_t jet = 0, program = RING / 2;
      static unsigned long last = 0;
      static uint8_t flash = 0;
      unsigned long dt = min(now - last, 50UL);
      last = now;
      jet = (jet + dt * 413 / 100) % RING;
      program = (program + dt * 346 / 100) % RING;
      for (uint8_t i = 0; i < LIGHT_COUNT; i++) {
        glow[i] = glow[i] * 4 / 5;
        glowB[i] = glowB[i] * 4 / 5;
      }
      glow[jet / 256] = 255;
      glowB[program / 256] = 255;
      if ((program + RING - jet) % RING < 128) {                  // caught: derez, and a new Program across the ring
        flash = 255;
        program = (jet + RING / 2) % RING;
        memset(glowB, 0, sizeof(glowB));
      }
      for (uint8_t i = 0; i < LIGHT_COUNT; i++) {
        uint16_t r = (0x6F * glow[i] + 0xFF * glowB[i]) / 255 + flash;
        uint16_t g = (0xC3 * glow[i] + 0x41 * glowB[i]) / 255 + flash;
        uint16_t b = (0xDF * glow[i] + 0x0D * glowB[i]) / 255 + flash;
        lights.setPixelColor(i, min(r, 255), min(g, 255), min(b, 255));
      }
      flash = flash * 3 / 4;
      break;
    }
    case STEADY:
      for (uint8_t i = 0; i < BAR_LIGHTS; i++) setLevel(BAR + i, CYAN, 110);
      for (uint8_t i = 0; i < WARN_LIGHTS; i++) setLevel(WARN + i, WARN_COLOURS[i], 110);
      for (uint8_t c = 0; c < SHIELD_LIGHTS; c++) setLevel(SHIELD + c, CYAN, 110);
      break;
    default:
      break;  // OFF
  }
}

// One frame of the EMP light show, t ms after the press, with its sound.
//   Charge: the first modules flicker brighter while the pitch rises.
//   Blast: a white front races down the string with a fading blue wake; a low boom.
//   Afterglow: blue-white sparks with crackles, fading out.
void drawEmpShow(unsigned long t) {
  if (t < EMP_CHARGE_MS) {
    uint8_t v = t * 255 / EMP_CHARGE_MS;
    for (uint8_t i = 0; i < 4; i++) {
      if (random(3)) lights.setPixelColor(i, v / 2, v / 2, v);
    }
    if (voiceIdle()) note(800 + t * 8, 25);
  } else if (t < EMP_BLAST_MS) {
    if (t - EMP_CHARGE_MS < 400 && voiceIdle()) boom(t - EMP_CHARGE_MS);
    int16_t front = (t - EMP_CHARGE_MS) * (LIGHT_COUNT + 6L) / (EMP_BLAST_MS - EMP_CHARGE_MS);
    for (int16_t i = 0; i < LIGHT_COUNT && i <= front; i++) {
      int16_t d = front - i;  // modules behind the front
      if (d == 0) lights.setPixelColor(i, 255, 255, 255);
      else if (d < 6) lights.setPixelColor(i, 0, 160 - d * 25, 255 - d * 30);
      else lights.setPixelColor(i, 20, 0, 40);  // faint violet trail
    }
  } else {
    uint8_t fade = 255 - (t - EMP_BLAST_MS) * 255 / (EMP_SHOW_MS - EMP_BLAST_MS);
    for (uint8_t i = 0; i < LIGHT_COUNT; i++) {
      if (random(6) == 0) lights.setPixelColor(i, fade / 2, fade / 2, fade);
    }
    if (random(4) == 0 && voiceIdle()) note(2500 + random(2000), 3);
  }
}

// Estimates the string's current (~18 mA per colour channel at full) and dims the frame if it is over
// LIGHT_BUDGET_MA, so no pattern can overload USB power. The buffer already includes the brightness cap.
void limitLightPower() {
  uint8_t *p = lights.getPixels();
  uint32_t sum = 0;
  for (uint16_t i = 0; i < LIGHT_COUNT * 3U; i++) sum += p[i];
  uint32_t ma = sum * 18 / 255;
  if (ma <= LIGHT_BUDGET_MA) return;
  for (uint16_t i = 0; i < LIGHT_COUNT * 3U; i++) p[i] = (uint32_t)p[i] * LIGHT_BUDGET_MA / ma;
}

// ---- Buzzer ----
// Timer2 runs once per cycle of the note: COMPA switches the buzzer on, COMPB switches it off, so the duty cycle is
// OCR2B / OCR2A. updateVoice() lowers OCR2B over the note for the plucked decay. 62 Hz minimum.
volatile uint32_t beepCycles = 0;
uint8_t voiceTop = 0;
unsigned long voiceAt = 0, voiceMs = 0;

const Note *sequence = NULL;     // the effect playing, NULL = none
bool sequenceInFlash = true;     // the cockpit's own effects live in flash, the game's figure in RAM
uint8_t sequenceIndex = 0;

Note noteAt(const Note *seq, uint8_t i) {
  if (!sequenceInFlash) return seq[i];
  Note n;
  n.hz = pgm_read_word(&seq[i].hz);
  n.ms = pgm_read_word(&seq[i].ms);
  return n;
}

void play(const Note *sfx) { playFigure(sfx, true); }  // the cockpit's own effects (PROGMEM)

void playFigure(const Note *figure, bool inFlash) {
  sequence = figure;
  sequenceInFlash = inFlash;
  sequenceIndex = 0;
  Note first = noteAt(figure, 0);
  note(first.hz, first.ms);
}

// The next note of a running effect once the current one is over; the decay of the current note meanwhile.
void updateVoice(unsigned long now) {
  if (voiceMs && now - voiceAt < voiceMs) {
    uint8_t duty = voicePeak - (uint8_t)((uint32_t)(voicePeak - voiceTail) * (now - voiceAt) / voiceMs);
    if (BUZZER_ON_D10) {
      OCR1B = (uint32_t)(OCR1A + 1UL) * duty / 100;
    } else {
      uint8_t on = max(1UL, (voiceTop + 1UL) * duty / 100);
      if (on != OCR2B) OCR2B = on;
    }
    return;
  }
  if (voiceMs && BUZZER_ON_D10) silence();  // Timer1 runs until stopped; Timer2 counts its own cycles
  voiceMs = 0;
  if (sequence == NULL) return;
  Note n = noteAt(sequence, ++sequenceIndex);
  if (n.ms == 0) sequence = NULL;
  else note(n.hz, n.ms);
}

bool voiceIdle() { return voiceMs == 0 && sequence == NULL; }

// An explosion, the chip way: noise (a random pitch every 8 ms) whose centre slides from 2 kHz down to 400 Hz over
// 400 ms; the rumble motor carries the low end.
void boom(unsigned long t) {
  unsigned int centre = 2000 - min(t, 400UL) * 4;
  note(centre / 2 + random(centre), 8);
}

void stopVoice() {
  sequence = NULL;
  voiceMs = 0;
  silence();
}

void silence() {
  if (BUZZER_ON_D10) {
    TCCR1A = 0;           // OC1B disconnected: the pin is a plain low output again
    digitalWrite(PIN_BUZZER, LOW);
  } else {
    beepCycles = 0;
  }
}

// One plucked note (a hz of 1 rests for ms).
void note(unsigned int hz, unsigned int ms) {
  voiceAt = millis();
  voiceMs = ms;
  if (voicePeak == 0 || hz <= 1) {
    silence();
    return;
  }
  if (BUZZER_ON_D10) {
    uint32_t top = F_CPU / max(hz, 31u) - 1;  // prescaler 1: 31 Hz to well above hearing
    uint8_t prescale = _BV(CS10);
    if (top > 65535) { top = F_CPU / 8 / hz - 1; prescale = _BV(CS11); }
    TCCR1A = _BV(COM1B1) | _BV(WGM11) | _BV(WGM10);
    TCCR1B = _BV(WGM13) | _BV(WGM12) | prescale;
    OCR1A = top;
    OCR1B = (top + 1) * voicePeak / 100;
    return;
  }
  hz = max(hz, 62u);
  static const uint16_t PRESCALE[] = { 1, 8, 32, 64, 128, 256, 1024 };
  uint32_t ticks = F_CPU / hz;
  uint8_t sel = 0;
  while (ticks / PRESCALE[sel] > 256) sel++;
  uint8_t top = ticks / PRESCALE[sel] - 1;
  voiceTop = top;
  uint8_t onTicks = max(1UL, (top + 1UL) * min(voicePeak, 50) / 100);
  noInterrupts();
  TCCR2A = _BV(WGM21);   // CTC: count to OCR2A, then restart
  TCCR2B = sel + 1;      // CS22..CS20 = 1..7 selects the prescaler above
  OCR2A = top;
  OCR2B = onTicks;
  TCNT2 = 0;
  beepCycles = (uint32_t)hz * ms / 1000 + 1;
  TIMSK2 = _BV(OCIE2A) | _BV(OCIE2B);
  interrupts();
}

ISR(TIMER2_COMPA_vect) {
  if (beepCycles == 0) {
    TIMSK2 = 0;
    PORTB &= ~_BV(PORTB0);
    return;
  }
  beepCycles--;
  PORTB |= _BV(PORTB0);
}

ISR(TIMER2_COMPB_vect) {
  PORTB &= ~_BV(PORTB0);
}

void updateRumble(unsigned long now) {
  if (rumbleSteady && now - rumbleSteadyAt > RUMBLE_HOLD_MS) rumbleSteady = 0;
  uint8_t level = rumbleSteady;
  if ((long)(rumblePulseUntil - now) > 0 && rumblePulse > level) level = rumblePulse;
  if (level != rumbleShown) {
    analogWrite(PIN_RUMBLE, level);
    rumbleShown = level;
  }
}

// "<row>,<text>": one display row, padded with spaces. In the text, \0-\7 are the custom glyphs,
// \> and \< the display's built-in arrows, and \# a solid block.
void handleLcdRow(const char *p) {
  if ((p[0] != '0' && p[0] != '1') || p[1] != ',') return;
  uint8_t row = p[0] - '0';
  p += 2;
  uint8_t col = 0;
  while (*p && col < 16) {
    uint8_t cell = (uint8_t)*p++;
    if (cell == '\\' && *p) {
      char e = *p++;
      if (e >= '0' && e <= '7') cell = e - '0';
      else if (e == '>') cell = 0x7E;
      else if (e == '<') cell = 0x7F;
      else if (e == '#') cell = 0xFF;
      else cell = (uint8_t)e;
    }
    gameLcd[row][col++] = cell;
  }
  while (col < 16) gameLcd[row][col++] = ' ';
}

// ---- LCD ----

// PCF8574 backpack wiring: P0 = RS, P1 = RW, P2 = EN, P3 = backlight, P4-P7 = D4-D7.
const uint8_t LCD_RS = 0x01, LCD_EN = 0x04, LCD_LIGHT = 0x08;

// Sends one 4-bit nibble (the high half of 'value'); the falling edge of EN latches it.
void lcdNibble(uint8_t value, uint8_t mode) {
  uint8_t data = (value & 0xF0) | mode | LCD_LIGHT;
  Wire.beginTransmission(lcdAddress);
  Wire.write(data | LCD_EN);
  Wire.write(data);
  Wire.endTransmission();
}

// One byte as two nibbles in a single I2C transmission (~0.5 ms at 100 kHz).
void lcdSend(uint8_t value, uint8_t mode) {
  uint8_t high = (value & 0xF0) | mode | LCD_LIGHT;
  uint8_t low = (uint8_t)(value << 4) | mode | LCD_LIGHT;
  Wire.beginTransmission(lcdAddress);
  Wire.write(high | LCD_EN);
  Wire.write(high);
  Wire.write(low | LCD_EN);
  Wire.write(low);
  Wire.endTransmission();
}

void lcdGlyph(uint8_t slot, const uint8_t rows[8]) {
  lcdSend(0x40 | (slot << 3), 0);  // set the CGRAM address
  for (uint8_t i = 0; i < 8; i++) lcdSend(rows[i], LCD_RS);
  lcdCursorRow = 255;              // the address counter now points into CGRAM
}

void lcdBegin() {
  Wire.begin();
  Wire.setWireTimeout(3000, true);  // a loose I2C wire must not freeze the controller
  for (uint8_t a = 0x20; a <= 0x3F && !lcdAddress; a++) {
    if (a == 0x28) a = 0x38;        // PCF8574 is 0x20-0x27, PCF8574A is 0x38-0x3F
    Wire.beginTransmission(a);
    if (Wire.endTransmission() == 0) lcdAddress = a;
  }
  if (!lcdAddress) return;

  // Reset into 4-bit mode (HD44780 datasheet, "initializing by instruction").
  delay(50);
  lcdNibble(0x30, 0); delayMicroseconds(4500);
  lcdNibble(0x30, 0); delayMicroseconds(4500);
  lcdNibble(0x30, 0); delayMicroseconds(150);
  lcdNibble(0x20, 0);
  lcdSend(0x28, 0);   // 4-bit, two lines, 5x8 font
  lcdSend(0x0C, 0);   // display on, no cursor
  lcdSend(0x06, 0);   // write left to right
  lcdSend(0x01, 0);   // clear
  delay(2);
  for (uint8_t i = 0; i < 8; i++) lcdGlyph(i, GLYPHS[i]);
  memset(lcdWant, ' ', sizeof(lcdWant));
  memset(lcdShown, ' ', sizeof(lcdShown));
}

// Writes up to LCD_CELLS_PER_LOOP changed cells, moving the cursor only when it must.
void lcdFlush() {
  uint8_t budget = LCD_CELLS_PER_LOOP;
  for (uint8_t r = 0; r < 2; r++) {
    for (uint8_t c = 0; c < 16; c++) {
      if (lcdWant[r][c] == lcdShown[r][c]) continue;
      if (lcdCursorRow != r || lcdCursorCol != c) lcdSend(0x80 | (r ? 0x40 : 0) | c, 0);
      lcdSend(lcdWant[r][c], LCD_RS);
      lcdShown[r][c] = lcdWant[r][c];
      lcdCursorRow = r;
      lcdCursorCol = c + 1;
      if (--budget == 0) return;
    }
  }
}

void lcdText(uint8_t row, const char *text) {
  for (uint8_t c = 0; c < 16; c++) lcdWant[row][c] = *text ? (uint8_t)*text++ : ' ';
}

// lcdText for a string in flash: lcdTextP(row, PSTR("...")).
void lcdTextP(uint8_t row, const char *text) {
  for (uint8_t c = 0; c < 16; c++) {
    char ch = pgm_read_byte(text);
    lcdWant[row][c] = ch ? (uint8_t)ch : ' ';
    if (ch) text++;
  }
}

void lcdRaw(uint8_t row, const uint8_t *cells) {
  memcpy(lcdWant[row], cells, 16);
}

// The title: an octahedron at each end (they spin while the cockpit is idle) and the letters between.
void titleRow() {
  lcdTextP(0, PSTR("   A X I O M"));
  lcdWant[0][0] = 7;
  lcdWant[0][15] = 7;
}

// The cockpit's own screen, without the game (or when the game has nothing to show):
//   idle     the title, and COCKPIT READY taking turns with what the link is doing
//   touched  for three seconds: the pressed buttons (F E M A K R) and the live stick, throttle and twist
void drawOwnScreen(unsigned long now) {
  if (now < readoutUntil) {
    char text[17];
    snprintf_P(text, sizeof(text), PSTR(" AXIOM  %c%c%c%c%c%c"),
             fireButton.stable ? 'F' : '.', empButton.stable ? 'E' : '.',
             menuButton.stable ? 'M' : '.', armSwitch.stable ? 'A' : '.', lockButton.stable ? 'K' : '.',
             ribbonButton.stable ? 'R' : '.');
    lcdText(0, text);
    lcdWant[0][0] = 7;
    int x = (int)(analogRead(PIN_JOY_X) * 99L / 1023);
    int y = (int)(analogRead(PIN_JOY_Y) * 99L / 1023);
    int twist = (int)(analogRead(PIN_TWIST) * 99L / 1023);
    int throttle = (int)(readThrottle() * 99L / 1023);
    snprintf_P(text, sizeof(text), PSTR("THR%02d X%02dY%02dT%02d"), throttle, x, y, twist);
    lcdText(1, text);
    return;
  }
  titleRow();
  bool second = (now / 3000) % 2 == 1;
  lcdTextP(1, !second ? PSTR("  COCKPIT READY") : gameActive ? PSTR("   GAME LINKED") : PSTR("  AWAITING LINK"));
}

void updateLcd(unsigned long now, bool idle) {
  if (!lcdAddress) return;
  // The octahedron spins while the cockpit is idle (the game's title uses the same glyph) and rests in flight.
  if (idle && now - lastSpinFrame >= STANDBY_FRAME_MS) {
    lastSpinFrame = now;
    spinFrame = (spinFrame + 1) % 4;
    lcdGlyph(7, SPIN[spinFrame]);
    spinning = true;
  } else if (!idle && spinning) {
    lcdGlyph(7, GLYPHS[7]);
    spinning = false;
  }
  if (showcaseAt) showcaseScreen(now - showcaseAt);
  else if (now < nameUntil) {
    char text[17];
    snprintf_P(text, sizeof(text), PSTR("LIGHTS: %S"), PATTERN_NAMES[pattern]);
    lcdText(0, text);
    lcdTextP(1, PSTR("MENU+LOCK  NEXT"));
  } else if (!gameActive || (attract && attractLcd)) drawOwnScreen(now);
  else memcpy(lcdWant, gameLcd, sizeof(lcdWant));
  lcdFlush();
}
