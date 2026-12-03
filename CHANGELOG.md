# Changelog

## [Unreleased]

### Changed
- The stadium’s glass roof reveals kilometre-high towers and a cloud deck lit from below. The Spire rises through the clouds to the north-east.
- The ribbon lesson's skim follows a lane of light dashes beside a long ribbon, flagged SKIM until you're on it.
- The officials' five start lamps light through the final wave's warning and go out together as the fight begins.
- Skimming a light ribbon surges the jet toward boost speed, the closer the stronger, and the speed line reads SURGE.
- The HUD shows less: the system and controller lines only on the menu and pause, no words around the throttle and boost bars except a zone or PULL BACK, weapon rows only once issued, one counter at a time, and no radar label.
- On the rail, slowing down lets the jet turn more sharply.
- Lesson prompts are shorter, and painting targets for missiles is now called tracking.
- The announcer ends a match with "Match complete. Gate open."
- The menu's two jets fly in the palette's own cyan and orange.
- The Player Light Jet's hull is dark graphite with a soft edge glow, so its light lines stand out.
- The stadium's final wave stands about 660 m from the exit gate.
- Weapon rows rest at half brightness and light up when their weapon is used or changes.
- A target's distance turns white once it's inside LOCK range.
- A kill mark swells once and fades, chained kills flash at most every 0.35 s, and TARGETS pulses as each counts.
- A hit's flash on the sight holds a moment longer, then fades.
- The Player Light Jet is redesigned, with light lines along its contours, throttle at the wingtips and three shield lights on the stern.
- The ship takes a little longer to materialize at the start of a run.
- The ship's turns carry inertia: they build quickly and ease off after the stick is released.
- The closing iris's prompt reads SPEED UP.
- The camera sits further back and a little lower in the arena, to show more of the fight.
- HUD text is larger, so every label reads from the cockpit seat.
- Auto aim holds a target a little past the edge of its cone instead of flickering on and off it.
- The last shield cell keeps a bright core, so danger never looks like an enemy's orange.
- The CRT display mode no longer flickers, and its scanlines are softer.
- The cockpit's buzzer tones are all 200 Hz or higher, where every one is heard.

### Added
- Lightning strikes the clouds over the stadium in a pattern of short bursts.
- A light rumble ticks as each ring is scored.
- The stadium has recessed hangars, a docked Recognizer and a moving foundry lift behind glass.
- A hexagon gun sight, its wings level with the horizon, closes on a target when your shots will hit, with a click and a cockpit tick.
- The arena has a radar under the jet, with height shown as stalks and ribbons as traces.
- Enemies off screen get an edge mark with their distance, and V or R3 turns the camera to your target.
- The cockpit's display names the control each lesson asks for, and on the title asks for MASTER ARM on SAFE, then PLAY [FIRE].
- A calm British voice reports shields and flight control online as the entry ends.
- The cockpit's lights follow the game: a throttle bar beside the lever, the LINK, SLOW, FAST, PROX and EMP warnings, and the shield.
- Rumble on the cockpit and the Xbox controller gives a lock, a kill, a hit, the last shield cell and arming each their own feel.
- The results show your best time and thank you for flying.
- A run left alone returns to the title, ready for the next pilot.
- Light ribbons: hold RIBBON to lay a wall of light that derezzes any jet touching it, and skim beside one to charge boost.
- The arena teaches the ribbon after EMP: lay it, skim a standing ribbon to charge boost, then lead a Program on your tail into it.
- The tutorial's first match is inside a great stadium, and you leave it by flying out through its exit gate.
- A stadium announcer calls your arrival, each cleared sector, the final round, a crash and the match won.
- In the stadium, enemies rise out of the floor on lifts and only fire or fly once they reach their station.
- The grid floor is black glass that mirrors the world, faintly looking down and almost fully at a low angle.
- The rail's mouth opens into a hall of tapered piers with recessed foot lamps, a coffered ceiling and a glazed flank.
- The gaps lesson runs through a deep trench under a glass skylight, each lattice set in a gate.
- Far off behind the title, two light jets dogfight, and break away out of view when you press PLAY.
- The rail's last stretch has a glass flank and roof beside a drop, with numbered stadium bays and a lit gate ahead.
- The rail's ribs close up before each slow weave.
- An oversized gate opens into the MASTER ARM nave, where each target has a lit loading bay or a split overhead hatch.
- In the fast lesson, the drum’s hexagonal shutters close inside heavy, vented bulkheads.
- Fine dashes stream along the rail's walls and roof beside the jet, leaving the view ahead clear.
- Between lessons, three short glass stretches open the rail onto the city outside.
- A hit flashes the edge of the screen on the side the shot came from.

### Removed
- The tutorial's second slow weave; a longer glass stretch takes its place.
- The radar's range label.
- RETRY and RESTART LEVEL, which did what MAIN MENU does.
- The par time on the results.
- Looking around with the right stick; pressing it now turns the camera to your target.
- The two aim diamonds ahead of the ship, replaced by the sight.

### Fixed
- The floor's reflection no longer shows the distant city from the title screen.
- A floor lift waits while you fly low over it, so nothing rises into your jet.
- The ribbon duel's Program stays inside the stadium's walls.
- After a crash on the rail, the targets ahead come back, and each still counts once.
- The first LOCK target arrives ahead of you even when you skip the rings.
- After a crash in a LOCK lesson, the target arrives about 500 m ahead instead of 900.

## [0.2.2] - 2026-11-23

### Changed
- The cockpit's throttle is a 100 mm fader.
- The menu flies over a fixed floor grid, and the wider passage's walls, ribs, seams and floor bars sit on its lines.

### Added
- The Player Light Jet is the player ship, and it materializes in the entry and after every crash.
- Xbox controller support, with free look on the right stick in the arena and prompts that name its buttons.
- A death sequence: the ship breaks apart, the view cuts to the checkpoint, and the ship rebuilds before you fly on.
- Laser cut files for a 35 cm wide cockpit: its panel, body, knob and warning light boxes.
- A RIBBON button on the cockpit, for the light ribbons to come.
- The cockpit's rumble ticks as the throttle settles into cruise and buzzes when a boost fires.

### Fixed
- Pause didn't work while the ship was being rebuilt.
- The cockpit could stay silent when a wave was cleared.

## [0.2.1] - 2026-11-02

### Changed
- The entry's wall, roof and floor lines shoot out from behind the camera.

### Removed
- Prototype, arena and study scenes that predate the opening.
- The kit controller, including the game's support for it, and the roomy cockpit model.

### Fixed
- Checkpoints sounded the cockpit's shield hit tone.
- Pause menu options missed changes made on the title screen.
- Esc in a pause submenu resumed flight instead of stepping back.

## [0.2.0] - 2026-11-01

### Added
- Authored opening: menu, tutorial rail and first arena as one continuous flight.
- Entry sequence that builds the passage, ship and HUD around the camera while terminals print the build.
- One endless grid under the whole opening, beneath a dark cloud deck.
- Tutorial rail with seven lessons, checkpoints, lethal walls and electrified obstacles.
- First arena that seals the rail behind the ship and teaches LOCK and the EMP across its whole space.
- Tutorial guidance with one line at top centre, key chips, target flags and a lit next ring.
- Weapons panel laid out like a stores page, with MASTER ARM shown on it and on the reticle.
- Shield gauge above the throttle.
- Nose led rail flight with proximity warnings.
- Rechargeable boost on the throttle's final travel.
- Free flight arena with full rotation flight, lasers, gun aim assist and repeating encounters.
- LOCK missiles for 90–650 m targets.
- EMP: one destructive 180 m pulse per life.
- CRT display option that includes the HUD and menus.
- Twelve color palette across art and UI.
- Keyboard throttle option for use with the cockpit.
- Player Light Jet with 4K renders and a materialization preview, not yet in the game.
- UI showcase page.

### Changed
- Roadmap: 0.2 is the playable opening, 0.3 the procedural loop and 0.4 the vertical slice.
- HUD target count starts over for the arena.
- Desktop builds start on the authored opening.
- Help screen covers every control.
- Cockpit connection is an option, off by default.
- Throttle gauge has eight segments with speed in m/s.
- Cockpit stick and mouse hover drive menus like the keyboard.
- Menu and level floors fade into the sky.

### Fixed
- Cockpit LCD dropped to standby mid game, and reconnecting dismissed a paused run.
- HUD, results and LCD could miss updates or disagree.
- Slanted menu buttons misdrew their captions and focus markers.
- Shots flew crooked from a turning ship, and destroyed turrets could fire once more.
- Closing iris ignored the ship's rotated hull.
- Horizon glow painted over nearby scenery, and fog was uneven.

## [0.1.9] - 2026-10-20

### Added
- 3D menu title in Earth Orbiter Bold.
- Main menu look: colour grade, atmosphere, interface details and an idle signal glitch.
- Optional vector monitor look for the menu.
- Cockpit buzzer volume, light string test and EMP demo in standby.
- Laser cut panel file and cardboard mock up template for the cockpit.

### Changed
- Main menu backdrop recomposed.
- Version numbers follow development stages, and the menu shows the build's version.

### Removed
- Unused Unity template files.

### Fixed
- Glitch blocks stayed on screen after an event.
- 3D titles imported turned around.

## 0.1.8 - 2026-10-19

### Added
- Throttle responsive engine exhaust.
- Angular screen edge pulse on a shield hit.

## 0.1.7 - 2026-10-18

### Added
- Cockpit firmware: twist, EMP, MASTER ARM, rumble, dome lamp and a standby self test.

## 0.1.6 - 2026-10-02

### Added
- Another geometric construct in the menu backdrop.

## 0.1.5 - 2026-09-30

### Added
- Cockpit design: 3D model, wiring sheet and parts list.
- 16×2 LCD with game drawn screens.
- Proximity beeps with a HUD warning.

## 0.1.4 - 2026-09-29

### Added
- Arduino controller support, with automatic reconnect and keyboard fallback.
- Controller calibration.

## 0.1.3 - 2026-09-29

### Added
- Shield, turrets, barriers and a complete run: pause, finish, fail, retry and stats.
- Main menu, options, help, HUD, pause and results.
- Throttle sections with floor cues and a par time.

## 0.1.2 - 2026-09-29

### Added
- Hold to fire guns, aim reticles, breakable targets and a shatter effect.

## 0.1.1 - 2026-09-28

### Added
- Keyboard flight with throttle and a rear camera.

## 0.1.0 - 2026-09-24

### Added
- Prototype scene: geometric ship, corridor and camera.

[Unreleased]: https://github.com/Ronno7/Axiom/compare/v0.2.2...HEAD
[0.2.2]: https://github.com/Ronno7/Axiom/compare/v0.2.1...v0.2.2
[0.2.1]: https://github.com/Ronno7/Axiom/compare/v0.2.0...v0.2.1
[0.2.0]: https://github.com/Ronno7/Axiom/compare/v0.1.9...v0.2.0
[0.1.9]: https://github.com/Ronno7/Axiom/releases/tag/v0.1.9



Based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/). Versions follow the [roadmap](README.md#roadmap), not
Semantic Versioning. Versions before 0.1.9 have no tags.
