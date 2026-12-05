# Axiom

A flight shooter set in a world of light lines and dark glass. Flown on a custom Arduino cockpit, an Xbox controller
or the keyboard.

![The main menu](Axiom/Docs/images/menu.webp)

<h3 align="center">
  <a href="https://github.com/Ronno7/Axiom/releases/latest">Download 0.2.3</a> ·
  <a href="CHANGELOG.md">Changelog</a> ·
  <a href="https://ronno7.github.io/Axiom/">Showcase</a>
</h3>

0.2 is the playable opening: a menu, a tutorial rail and a stadium in one continuous flight, then three arena modes,
WAVES, FREE FOR ALL and RIBBON BATTLE. Windows only. The build isn't signed, so Windows may show a warning.

## Controls

| | Keyboard | Xbox controller |
| --- | --- | --- |
| Steer | WASD or arrows | Left stick |
| Twist | Z / C | LB / RB |
| Throttle, which stays where you leave it | Q / E | LT / RT |
| Boost | Hold E at full | Hold RT at full |
| Arm weapons | T | View |
| Guns | Space | A |
| Track targets, release to fire missiles | Hold Shift | Hold B |
| EMP | R | Y |
| Light ribbon | Hold F | Hold X |
| Look at your target, or back, while held | Hold V | Hold the right stick |
| Pause | Esc | Menu |

## Roadmap

| Version | |
| --- | --- |
| 0.1 | Prototype |
| **0.2** | **Playable opening** |
| 0.3 | One scored run: a generated rail, a court and the stadium |
| 0.4 | Vertical slice: one full lap with the city, final ship, real audio, finished UI |
| 0.5 | Alpha |
| 0.9 | Beta |
| 1.0 | Release |

## Directory

- [Cockpit](Axiom/Arduino/README.md): the hardware
- [Art palette](Axiom/Docs/ART_PALETTE.md)
- [Project board](https://github.com/users/Ronno7/projects/2) and [issues](https://github.com/Ronno7/Axiom/issues)

## Credits

- Voices: [Kokoro](https://huggingface.co/hexgrad/Kokoro-82M) text to speech (Apache 2.0), run locally with
  [kokoro-onnx](https://github.com/thewh1teagle/kokoro-onnx). Emma speaks for the cockpit, Bella for the stadium.
- Sound treatment: NumPy, SciPy and SoundFile.
- Font: [Share Tech Mono](https://fonts.google.com/specimen/Share+Tech+Mono) (SIL Open Font License).
- Cockpit: Arduino, with the [Adafruit NeoPixel](https://github.com/adafruit/Adafruit_NeoPixel) library.
- Built with Unity and Blender.
