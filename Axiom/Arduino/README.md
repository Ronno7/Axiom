# Cockpit

![The cockpit](cockpit/renders/hero.png)

A custom controller for Axiom: an Arduino Uno in a sloped desk box, 350 × 245 mm. Only one exists, so this is a build
record, not a how-to.

The electronics work on the bench. The throttle is a 100 mm fader, and the laser cut enclosure is next.

## Controls

| Control | Does |
| --- | --- |
| Stick | Steer. Moves through menus |
| Twist | Rudder |
| FIRE | Guns. Selects in menus |
| Throttle lever | Speed, with cruise in the middle |
| MASTER ARM | Flip cover switch. Nothing fires on SAFE |
| LOCK | Hold to paint up to four targets, release to fire missiles |
| EMP | The big red button. One pulse per life |
| MENU | Pause. Back in menus |
| RIBBON | Hold to lay a light ribbon |

Plus a 16×2 LCD and 16 lights the game drives (a throttle bar, the ARM, LOCK, MISSILE, PROX and EMP warnings and the
shield), a buzzer and rumble.

When the cockpit isn't flying (the game is closed, on its title, or a pad pressed PLAY), it plays its own idle lights:

| Combo | Does |
| --- | --- |
| Hold MENU, tap LOCK | Next light pattern: PULSE, SCAN, RAINBOW, DUEL (a cyan jet chases an orange Program and derezzes it), STEADY (every light on), OFF. Kept after power off |
| Hold MENU, press EMP | The showcase: a ten second systems check of the lights, buzzer, rumble and EMP dome |
| EMP alone, game closed | The EMP light show. Hold it to run the motor |

Touching any control with the game closed shows the live readout on the LCD for three seconds.

The firmware calibrates the cockpit, so every PC and build gets the same: it stretches the fader's usable travel
(`THROTTLE_LOW`, `THROTTLE_HIGH`, measured at its stops) to 0–1023. The stick and twist already span the range.

## Wiring

![Wiring](cockpit/wiring-cockpit.svg)

| Part | Pin |
| --- | --- |
| Stick X, Y, twist | A0, A1, A2 |
| Throttle fader | A3 |
| FIRE, EMP, MENU, LOCK, RIBBON | D2, D3, D4, D11, D9 |
| Rumble | D5 |
| LED string | D6 |
| MASTER ARM | D7 |
| Buzzer | D10 (Timer1 drives it in hardware) |
| EMP lamp | D12 |
| LCD (I²C) | A4, A5 |

## Protocol

USB serial at 115200 baud. ASCII lines, each ending in an XOR checksum (`*HH`).

| Direction | Message | Fields |
| --- | --- | --- |
| To PC, every 20 ms | `AX,x,y,throttle,fire,menu,twist,emp,arm,lock,ribbon*HH` | x, y, throttle, twist 0–1023. The rest 0 or 1 |
| To cockpit | `BZ,hz,ms*HH` | Buzzer |
| To cockpit | `BV,volume*HH` | Buzzer volume, 0–100 % (60 is the tuned voice, 0 silent) |
| To cockpit | `LT,row,text*HH` | One LCD row |
| To cockpit | `RM,level,ms*HH` | Rumble, 0–255 |
| To cockpit | `LA,mode*HH` | EMP lamp: off, on or blink |
| To cockpit | `LI,codes*HH` | The 16 panel lights in wiring order: `.` off, `C` Cyan, `L` Light, `E` Ember |
| To cockpit | `AT,screen*HH` | Not flying: play the idle lights until the next `LI`. `1`: draw the cockpit's own LCD screen too |

## Files

| | |
| --- | --- |
| [`AxiomCockpit/`](AxiomCockpit/AxiomCockpit.ino) | Firmware |
| `cockpit/make_cockpit.py` | Builds the Blender model, laser cut files, mock up template and warning light legends |
| `cockpit/cut/` | Laser cut files in inches, with materials and quantities in `parts.csv` |
| `cockpit/make_wiring.py` | Builds the wiring sheet |
