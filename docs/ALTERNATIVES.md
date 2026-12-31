# Other solutions

*[Español](ALTERNATIVAS.md)*

There are two approaches: **imitating** haptics from audio, as this project does, or **recovering the originals** by making the game believe the DualSense is connected by cable.

The alternatives in the table have not been tested here. The information comes from their own pages.

| Solution | Original haptics | What it needs | Drawback |
|---|---|---|---|
| This project | No | Nothing | It is an approximation |
| [dualsense-bt-audio](https://github.com/Ememas07/dualsense-bt-audio) | No, it uses Windows audio | Nothing | Also an approximation. It uses the controller's speaker too |
| [DualSense Client](https://github.com/DualSenseClient/DualSenseClient) | Yes, with its virtual controller. Without it, it uses audio | .NET 10. A driver for the virtual controller | More complete, but with more options to set up |
| USB cable | Yes | A cable | The cable |
| [DS5Dongle](https://github.com/awalol/DS5Dongle) | Yes | A Raspberry Pi Pico 2 W | You have to buy and flash the board |
| [DS-HapticLink](https://github.com/SURTUR-00/DS-HapticLink), [ds5haptics](https://github.com/alvarezdanielroberto-droid/ds5haptics), [DS5 Untethered](https://github.com/Midzer00/ds5-untethered) | Yes | A virtual USB controller (usbip-win2) | They install a driver |
| DSX | Depends on the version | Third-party software | Check what your version offers |

## Why this project does not use a virtual controller

It is the only software way to get the exact haptics and trigger effects chosen by the game. However, it requires a driver, and a virtual device may look suspicious in games with a kernel-level anti-cheat. This project chose not to install anything.

## Ideas for later

- Listen only to the game's audio (process loopback, Windows 10 2004 or later), so music and voice chat do not cause vibration.
- Vibration in the Xbox triggers. XInput does not support it.
- Per-game profiles.
