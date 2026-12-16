<p align="center">
  <img src="web/pictures/logo.webp" width="470" alt="There Was Traffic">
</p>

<p align="center">
  <strong><a href="https://nearbycoder.github.io/there-was-traffic/play/">Play in your browser</a></strong> ·
  <a href="https://nearbycoder.github.io/there-was-traffic/">Website</a> ·
  <a href="https://github.com/nearbycoder/there-was-traffic/releases/latest">Downloads</a> ·
  <a href="https://nearbycoder.github.io/there-was-traffic/media/trailer.mp4">Trailer</a>
</p>

Otto is a snail. He is late for a date at Café Lento, which is right across the street. You have the crosswalk button. Every improvement you can buy puts one more road between him and the café.

[![Six lanes of traffic at night, with Otto and his button on the near side and Café Lento on the far side](web/media/shot-late.webp)](https://nearbycoder.github.io/there-was-traffic/play/)

## Your first five minutes

1. **Press the button.** Every press fills the signal. Tap, click, hold, or use the space bar or a controller.
2. **Stop the traffic.** When the light turns green, vehicles pull up at the crossing. Tap one: the driver gets a fright and drops the cargo.
3. **Pick it all up.** Cargo is lettuce, and lettuce pays for **Roadworks**: shorter waits, better cargo and a whole new lane. Then another. There are six, from the Bikeway to the Milky Way.
4. **Claim what nobody came back for.** Enough copies of one item can be claimed in the Lost & Found for **Patience**.
5. **Go back for it.** Otto has always forgotten something. The street rolls up, he returns home into his **Shell**, and Patience buys pigeons that peck the button, moles that open cars from below, wet paint and a sinkhole.

There is an ending. It takes a little over an hour to get across.

## Controls

| | Press | Open and collect | Buy | Menus |
| --- | --- | --- | --- | --- |
| Touch | Tap or hold the button | Tap, or drag across the road | Tap a sign, or hold it to buy more | Tap the round buttons |
| Mouse | Click or hold the button | Click a vehicle, then pass over the cargo | Click a sign, or hold it | Click the round buttons |
| Keyboard | <kbd>Space</kbd>, or hold it | The arrow keys move a glove, <kbd>Tab</kbd> opens the nearest vehicle | <kbd>1</kbd> to <kbd>9</kbd> | <kbd>Shift</kbd> and an arrow key, <kbd>Esc</kbd> to leave |
| Controller | <kbd>A</kbd>, or hold it | The left stick moves the glove, <kbd>X</kbd> or the right trigger opens the nearest vehicle | <kbd>LB</kbd> and <kbd>RB</kbd> choose a sign, <kbd>Y</kbd> buys it | The D-pad, <kbd>B</kbd> to leave |

You can switch from one to the other at any moment. With a controller in your hands, the game shows its buttons wherever you need them, and every menu works without a pointer.

The mouse pointer is a glove, too: it is open over the road, closes around whatever it picks up, and points at things you can press. If you like the arrow of your system better, the settings have it.

The settings are behind the gear, <kbd>Esc</kbd> and the controller's Menu button. They have four pages:

- **General:** less shaking, no flashes, vibration.
- **Sound:** music and sound effects, each with a switch and a volume of its own.
- **Display:** resolution, full screen, frame rate, the size of the interface and the mouse pointer. What there is to choose depends on the device.
- **Controls:** the table above with pictures, and how fast the arrow keys and the controller move the glove.

The game saves by itself on the device or in the browser profile. Clearing the site's data removes the browser's save.

## Where to play

[The browser version](https://nearbycoder.github.io/there-was-traffic/play/) is the complete game and runs on computers, phones and tablets with a current browser. [The downloads](https://github.com/nearbycoder/there-was-traffic/releases/latest) come with SHA-256 checksums.

| Platform | Package |
| --- | --- |
| macOS | ZIP for Apple silicon, macOS 12 or later. The app has an ad hoc signature and is not notarized, so macOS says no the first time; after that, System Settings › Privacy & Security offers *Open Anyway*. Unity 7 has no player for Intel Macs: play in the browser there. |
| Windows | 64-bit ZIP. Extract the whole folder, then open `ThereWasTraffic.exe`. Windows may warn about an unknown publisher; *More info* then offers *Run anyway*. |
| Linux | x86-64 TAR.GZ. Extract it, then run `ThereWasTraffic.x86_64` next to its data folder. |
| Android | Signed ARM64 APK for Android 8 and later. |
| iPhone and iPad | Open [the browser version](https://nearbycoder.github.io/there-was-traffic/play/) in Safari, tap Share, then [Add to Home Screen](https://support.apple.com/guide/iphone/turn-a-website-into-an-app-iphea86e5236/ios). The IPA is for iOS 16 and later, unsigned, and has to be signed before it can be installed. There is also a build for the simulator on Apple silicon. |
| Your own web server | ZIP with the complete browser version. [Hosting notes](docs/Web.txt) |
| Soundtrack | The music as it plays in the game, lane by lane. |

## Working on the game

Open the `game` folder with Unity **7000.0.0b1** (the Unity 7 beta), open `Assets/Main.unity` and press Play.

- [Design](docs/Design.md): the loop, the lanes, every item, upgrade, flower and text message.
- [Style](docs/Style.md): how things are drawn, and the palette.
- [Pacing](docs/Pacing.md): how long everything takes, measured with simulated players.
- [Architecture](docs/Architecture.md): how the code is put together.
- [Building](docs/Build.md): every platform and this website, from the command line.

All pictures are drawn by the programs in [`art/src`](art/src) and all sounds and music are synthesised by the ones in [`art/audio`](art/audio). There are no bought or downloaded assets.

The lettering is [Lilita One](https://fonts.google.com/specimen/Lilita+One), [Overpass](https://overpassfont.org) and, for the loud words, [Bangers](https://fonts.google.com/specimen/Bangers), all under the [SIL Open Font License](art/fonts/OFL.txt).
