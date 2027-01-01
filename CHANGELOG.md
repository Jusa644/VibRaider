# Changelog

## 1.0.1

- New ARC Raiders profile: soft footsteps, sharper bursts, deeper explosions and less vibration from voices. Tuned with synthetic sounds so far.
- New "Audio from" selector to choose which Windows output to listen to, useful with audio mixers such as SteelSeries Sonar (not tested with Sonar itself). If that output disappears, it uses the Windows default until it comes back.
- Lower latency on Xbox controllers: in a simulated test, the median delay added by the program dropped from 12 ms to under 1 ms.
- Audio is read as soon as Windows delivers it, and the DualSense queue is half as long.
- Audio threads now ask Windows for audio priority, to avoid stutter when a game uses the whole CPU.

## 1.0.0

- First release.
