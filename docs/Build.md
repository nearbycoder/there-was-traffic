# Building

Everything here runs from the command line. Unity never opens a window.

## What you need

- Unity **7000.0.0b1** with the modules for the platforms you want: Web, macOS, Windows, Linux, Android (with its SDK, NDK and JDK), iOS
- Xcode for the two iOS builds
- Python 3.12 for the art, with the packages in [`art/requirements.txt`](../art/requirements.txt)

## The game

```sh
tools/build.sh                  # everything, into build/release
tools/build.sh web mac          # only these
tools/package.sh                # packs the release files with checksums, into build/assets
```

The platforms are `web`, `mac`, `windows`, `linux`, `android`, `ios` and `ios-simulator`. Each writes a log next to its result. If Unity is not where the Hub puts it, set `UNITY` to the editor's path. Unity allows one build per project folder at a time. To build several platforms at once, give each its own copy of `game` through `GAME_PROJECT`.

The web build is made as small as possible, and linking it takes ten to twenty minutes. `GAME_WEB_CODE=BuildTimes tools/build.sh web` is much quicker and good enough for trying things out.

**Android.** The first build creates a signing key in `~/.config/there-was-traffic/signing`. Keep a copy of that folder: an update only installs over the old version if it is signed with the same key. `TRAFFIC_SIGNING` chooses another folder. The key never belongs in this repository.

**iOS.** Both builds are unsigned. To put the game on a phone, open `build/release/ios/There Was Traffic.xcodeproj`, choose your team and run it.

## The website

```sh
tools/site.sh                   # puts the site and the browser version together, into build/site
tools/site.sh publish           # and pushes that to the gh-pages branch
```

The site itself is in [`web`](../web): plain HTML, CSS and JavaScript, with nothing to install. The game ends up in `/play/`.

## Checking the rules

```sh
dotnet run --project tools/sim -c Release
```

This plays the whole game with simulated people and prints how long everything takes. [Pacing.md](Pacing.md) explains the numbers. The same folder runs the tests of the rules without Unity.

## Redrawing the art

```sh
python3 -m venv art/.venv && art/.venv/bin/pip install -r art/requirements.txt
art/.venv/bin/python art/src/<name>.py      # draws one set into build/art/<name>
art/.venv/bin/python art/pack.py            # packs all sets into game/Assets/Resources/Art
art/.venv/bin/python art/web_pictures.py    # writes the pictures for the website and the loading screen
```

`art/audio/sfx.py` and `art/audio/music.py` write the sounds and the music.

## Filming the trailer

The trailer is made of eighteen scenes from [`Film.Scenes.cs`](../game/Assets/Editor/Film.Scenes.cs). Each of them is filmed inside the running game, one picture at a time, so it is always smooth and always the same. In the editor, also without a window, start the game and call `Film.Shoot("Mayhem")`. The films land in `game/Screenshots/film`, and then

```sh
art/.venv/bin/python art/trailer.py build/trailer            # --draft for a quick look
```

cuts them on the beat, puts up the signs with the captions and mixes the sound from the music masters and from what was heard in the game. It needs `ffmpeg`.
