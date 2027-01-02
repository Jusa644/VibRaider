# Changelog

## 1.0.4

Tried in ARC Raiders with a DualSense over Bluetooth, using "Ignore": in a session of about 10 minutes, 0.2% of the vibration had to be shortened and nothing failed to send. The delay slider and its button have only been checked without a controller.

- New "Vibration delay" slider, from 0 to 400 ms, to match the sound of Bluetooth headphones. "Calibrate" plays a tap every second so you can find the value; it stops by itself after two minutes.
- Opening VibRaider again brings up the window that is already open.
- "Test vibration" explains why when no controller can vibrate.
- It tells you if your settings cannot be saved in that folder.
- The gap warning goes away once the sound stops.
- "Ignore" keeps following the same program when several copies of it are open.
- Sound problems are explained in plain words.

## 1.0.3

Not yet tried on a real controller: checked with automated tests and by using the window.

- New window: clear connection status, switches, a short explanation for each slider, light and dark mode following Windows, and sharp text on scaled displays. It can be used with the keyboard, and the tray icon has a menu.
- New "Ignore" option: leaves out the sound of one program, such as music or voice chat. Vibration arrives about 40 ms later while it is in use. It only looks at the names of running programs and does not open any of them. Game launchers cannot be chosen, because that would also silence the game.
- Each profile remembers its own sliders, and "Reset" returns them to their initial values.
- The vibration test now goes side by side: left first, then right.
- The program notices when the DualSense is turned off, even in silence.
- It tells you when there are gaps in the vibration.
- Settings are saved automatically while the program is open, not only when it closes.

## 1.0.2

Not yet tried on a real controller: checked with automated tests, real game audio and a simulated slow connection.

- Motor protection: if vibration stays very strong for many seconds in a row, it slowly eases off, to half at most. Short hits still come through at full strength, and it recovers after a rest. Controller makers publish no limit that we know of, so this one is a cautious choice.
- Smoother vibration when Bluetooth cannot keep up: instead of dropping a piece, the two weakest neighbouring pieces are blended, with no jump.
- Less work when nothing is playing: in a test, idle CPU use went from 0.9% to 0.3% of one core.
- The window stops refreshing while minimized to the tray.

## 1.0.1

- New ARC Raiders profile: soft footsteps, sharper bursts, deeper explosions and less vibration from voices. Tuned with synthetic sounds and tried in a short match.
- New "Audio from" selector to choose which Windows output to listen to, useful with audio mixers such as SteelSeries Sonar (not tested with Sonar itself). If that output disappears, it uses the Windows default until it comes back.
- Lower latency on Xbox controllers: in a simulated test, the median delay added by the program dropped from 12 ms to under 1 ms.
- Audio is read as soon as Windows delivers it.
- Audio threads now ask Windows for audio priority, to avoid stutter when a game uses the whole CPU.

## 1.0.0

- First release.
