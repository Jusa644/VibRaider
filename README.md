<div align="center">

**English** | [Español](README.es.md)

<img src="logo/portada.gif" width="560" alt="Helmeted character holding a vibrating controller">

# VibRaider: ARC Raiders controller vibration over Bluetooth

**Feel ARC Raiders on PC without the cable.**<br>
Vibration for DualSense (PS5) and Xbox controllers on Windows. It also works with other games.

<a href="../../releases/latest"><img src="logo/download.svg" width="340" alt="Free download"></a>

[ARC Raiders](#arc-raiders-controller-not-vibrating-on-pc) · [Usage](#usage) · [The window](#the-window-part-by-part) · [Updates](#updates) · [Compatibility](#compatibility) · [Help](#help-and-support)

</div>

## Why I made this

While playing ARC Raiders on PC, I noticed that my DualSense only vibrated when connected by cable. Over Bluetooth there was no vibration at all. I ran into the same thing with my Xbox Series S/X controller.

I couldn't find a native solution in the game, so I decided to make this tool. I'm sharing it for free, with all the code, in case you have the same problem.

## ARC Raiders controller not vibrating on PC?

If you play ARC Raiders with a wireless controller and feel nothing, this is what VibRaider can do:

| Your case | With VibRaider |
|---|---|
| DualSense (PS5) over Bluetooth, no vibration | It vibrates with the sound of the game. Tested in ARC Raiders with 1.0.4 |
| Xbox Series X\|S controller over Bluetooth, no vibration | Supported, but not tested yet on a real controller over Bluetooth |
| DualSense by cable | You do not need it: the game already uses its own haptics |

Choose the **ARC Raiders** profile for soft footsteps, sharper bursts, deeper explosions and less vibration from voices.

This is an unofficial tool. Before using it, read the section about [games with anti-cheat](#games-with-anti-cheat).

## What it does

It listens to the Windows audio output, turns it into vibration and sends it to the controller, so you can feel shots, impacts and explosions.

- **No installation:** no drivers or extra software.
- **Leaves the game alone:** it does not access its process or simulate buttons.
- **Private:** audio is not recorded and never leaves your PC.
- **Adjustable:** strength, frequency, impact detail and adaptive triggers.

> **These are not the game's original haptics.** They are an approximation made from audio. For the originals over Bluetooth, see the [alternatives](docs/ALTERNATIVES.md).

## Usage

1. Connect the controller over Bluetooth.
2. [Download](../../releases/latest) and open `VibRaider.exe`. You can also [build it yourself](#build).
3. Click **Test vibration**: the left side vibrates first, then the right. Then [adjust the sliders](#how-to-adjust-the-sliders) to taste.
4. Minimize it and play. It stays in the system tray: double-click to open it again, or right-click to exit.

The program is in Spanish if Windows is in Spanish, and in English otherwise.

> The program is not signed, so Windows may show a warning when you open it. If you prefer, review the code and build it yourself.

## The window, part by part

<p align="center"><img src="docs/window.png" width="760" alt="VibRaider window with eight numbers: status, profile, audio from, ignore, delay, test vibration, sliders and PS5 triggers"></p>

| | Part | What it is for |
|---|---|---|
| **1** | Status | Shows whether everything is working. Green: working. Gray: disabled or not connected. Orange: there are gaps in the vibration. Red: a sound problem. The switches choose which controllers vibrate, and the bar below shows the vibration live |
| **2** | Profile | **General** works with any game. **ARC Raiders** adds soft footsteps, sharper bursts, deeper explosions and less voice vibration. Each profile remembers its own sliders |
| **3** | Audio from | Which Windows output it listens to. By default it follows the one you are using. With mixers that create their own outputs, such as SteelSeries Sonar, choose the game channel |
| **4** | Ignore | Leaves out the sound of one program, such as music or voice chat. See its [limits](#limitations) |
| **5** | Delay | Makes the vibration wait a little, up to 400 ms, to match the sound of Bluetooth headphones. **Calibrate** helps you [find the value](#bluetooth-headphones) |
| **6** | Test vibration | Vibrates the left side first, then the right. Use it to check the controller without opening the game |
| **7** | Sliders | Change how the vibration feels. **Reset** returns those of the selected profile to their initial values |
| **8** | PS5 triggers | Resistance in L2 and R2, and recoil in R2 when it is pressed **and** an impact is heard at the same time. This is experimental: [keep them off when playing online](#games-with-anti-cheat) |

### How to adjust the sliders

Start with the initial values and move one slider at a time. You feel the change right away, and it is saved automatically.

| Slider | What it controls | Raise it if… | Lower it if… |
|---|---|---|---|
| Strength | Overall intensity | The vibration feels weak | It becomes annoying |
| Maximum frequency | Highest frequency that vibrates continuously | You want more detail | You notice a buzz |
| Ignore quiet sounds | The minimum volume that vibrates | It vibrates all the time | You miss soft sounds, such as footsteps |
| Impact detail | The sharp attack of shots and impacts (DualSense only) | Shots feel soft | Impacts are too sharp |

### Bluetooth headphones

With Bluetooth headphones, sound usually arrives later than vibration. To match them:

1. Put your headphones on, connect the controller and pause any music or video.
2. Click **Calibrate**. A tap plays every second and the controller vibrates with it.
3. Move the slider: raise it if you feel the hit before you hear it, and lower it if you feel it after.
4. When they match, click **Stop**. The value is saved automatically and applies to both profiles.

With wired headphones or a USB dongle, you can normally leave it at 0.

### Dark mode

The window uses the light or dark theme that Windows has when you open it. This example also ignores Spotify: its music no longer makes the controller vibrate, and the sound status says so.

<p align="center"><img src="docs/window-dark.png" width="760" alt="VibRaider window in dark mode, ignoring the sound of Spotify"></p>

## Updates

| Version | What's new |
|---|---|
| **1.0.4** | Delay slider with a button to calibrate it, made for Bluetooth headphones, and six fixes |
| 1.0.3 | New window with dark mode, option to ignore the sound of one program, separate sliders for each profile, and a left/right test |
| 1.0.2 | Motor protection, smoother vibration when Bluetooth is saturated, and lower CPU use when idle |
| 1.0.1 | ARC Raiders profile (experimental), "Audio from" selector to choose the sound output, and lower latency on Xbox controllers |
| 1.0.0 | First version |

**1.0.4 has been tested in ARC Raiders** with a DualSense over Bluetooth. The delay slider and its button have only been checked without a controller.

**[See all versions and downloads](../../releases)**

To update, close VibRaider and replace your `VibRaider.exe` with the new one. Keep it in the same folder and your settings stay.

**In development:** an experimental beta that uses AI, running locally, to improve sound detection. It focuses on ARC Raiders, and I later want to work on a "general" version for all games. No release date yet.

## Compatibility

| Controller | Vibration | Triggers | Status |
|---|---|---|---|
| DualSense over Bluetooth | Stereo haptics | Yes | Vibration tested in ARC Raiders with 1.0.4. Triggers **untested** on a real controller |
| DualSense Edge over Bluetooth | Stereo haptics | Yes | **Untested** |
| Xbox over Bluetooth | Two motors, low and high | No | **Untested** on a real controller |
| Xbox Series over USB | Two motors, low and high | No | Vibration tested outside the game |
| DualSense over USB | Inactive | No | The game already uses its own haptics |
| Xbox 360 and virtual controllers (Steam Input, ViGEm) | Inactive | No | Ignored to avoid double vibration |

Requires 64-bit Windows 10 or 11.

## Next goals

- Confirm Xbox vibration over Bluetooth.
- Support third-party controllers beyond the official Sony and Microsoft models. Not available yet.

Do you have a controller from another brand? [Open an issue](https://github.com/Jusa644/VibRaider/issues) with the model and how it connects.

## Limitations

- The ARC Raiders profile only reacts to what Windows is playing. It does not know who makes a sound or where they are.
- With Bluetooth headphones, sound usually arrives later than vibration. You can [match them](#bluetooth-headphones) with the delay slider, or use wired headphones or a USB dongle.
- If two DualSense controllers are connected, only one vibrates.
- It listens to everything that plays on the selected output, so music or voice chat can also make the controller vibrate. Use **Ignore** to leave one program out.
- With **Ignore**, vibration arrives about 40 ms later and every Windows output is heard at once, so "Audio from" is disabled. Only one program can be ignored. It has been tested on Windows 11; if your Windows does not support it, the program tells you.
- If the game sends its own vibration to the Xbox controller or its own trigger effects, it competes with this program. Disable one of them.
- If vibration stays very strong for many seconds in a row, the program slowly eases it off to look after the motors. It reduces strain but cannot rule out wear.
- Bluetooth headphones and a busy 2.4 GHz Wi-Fi can compete with the controller for the signal and cause small gaps.
- If the program is forced to close, the triggers may stay stiff until you turn the controller off and on.

## Games with anti-cheat

**No one can guarantee that an anti-cheat will not flag this program.** Embark Studios has not approved it. Use it at your own risk.

What it does and does not do:

| | Vibration only (default) | With PS5 triggers |
|---|---|---|
| Accesses the game, its files or its memory | No | No |
| Installs drivers or needs administrator rights | No | No |
| Creates virtual controllers or simulates buttons | No | No |
| Connects to the internet | No | No |
| Looks at the names of running programs | Only if you use "Ignore" | Only if you use "Ignore" |
| Reads what you press on the DualSense | No | Yes, to know how far R2 is pressed |
| Can affect how you press the trigger | No | Yes, the trigger vibrates and resists |

ARC Raiders [analyzes player input patterns](https://arcraiders.com/news/ensuring-fair-play), so **keep PS5 triggers off when playing online**. If you do not want to take any risk, use a cable and the game's own haptics, or ask the game's support team first.

## Help and support

Something not working, got an idea, or tested it with another controller or game? [Open an issue](../../issues) and tell me. It helps a lot if you include:

- Your controller and whether it is connected over Bluetooth.
- The game.
- What the program shows under DualSense, Xbox and Sound.

You can also support the project with a star, by sharing it or by contributing code.

## Build

Run `compilar.cmd`. It uses the C# compiler included with Windows and puts the program in `build\`.

Tests without a controller:

```powershell
Start-Process build\VibRaider.exe -ArgumentList '--autotest','resultado.txt' -Wait
```

Test with the controller connected (vibrates for a second and a half, listens for 5 and turns the triggers on meanwhile):

```powershell
Start-Process build\VibRaider.exe -ArgumentList '--diagnostico','resultado.txt' -Wait
```

## Credits

- [SAxense](https://github.com/egormanga/SAxense), by Sdore: Bluetooth haptics format.
- [TriggerEffectGenerator](https://gist.github.com/Nielk1/6d54cc2c00d2201ccb8c2720ad7538db), by Nielk1: trigger effects.
- [hid-playstation](https://github.com/torvalds/linux/blob/master/drivers/hid/hid-playstation.c), from Linux: report structure.

Unofficial project, not affiliated with Sony, Microsoft or Embark Studios. [MIT](LICENSE) license.
