# Architecture

```
art/            Python that draws every sprite (kit/inkkit.py, src/*.py), packs them, writes the music and the sounds, and cuts the trailer
game/           the Unity 7 project
  Assets/Scripts/Core    rules, numbers, save data, all words. Plain C# without UnityEngine. Assembly Traffic.Core
  Assets/Scripts/World   the street: vehicles, cargo, the button, Otto, effects, camera, the ending. Assembly Traffic.Game
  Assets/Scripts/UI      the interface, made with UI Toolkit. Assembly Traffic.Game
  Assets/Scripts/Audio   music in layers, and sounds. Assembly Traffic.Game
  Assets/Scripts/App     start-up, input, saving, vibration, tools for testing. Assembly Traffic.Game
  Assets/Editor          builds, import rules, and a camera that films the game without a window
  Assets/Tests/Core      tests of the rules
  Assets/Resources       the packed pictures, fonts, style sheets, sounds
  Assets/WebGLTemplates  the page around the browser version
tools/sim       a console program that plays the game with simulated people, to tune the pacing. It also runs the tests without Unity
tools/*.sh      build, package and publish
web/            the website
```

C# 12, one namespace (`Traffic`), no third-party packages, and nothing hidden in scenes or prefabs: `App` builds everything in code.

## Who does what

`Game` owns the rules. The world and the interface call its methods and listen to its events. They never change a number themselves, so the same rules run in the game, in the tests and in the simulator.

```csharp
public enum Lane { Bike, Road, Rail, Water, Runway, Stars }
public enum Side { Left, Right }                        // the left queue faces right, and the other way round

game.Tick(dt);                                          // time passes: pigeons peck, moles open things, trucks come and go
game.Press(PressBy.Hand);                               // at most 15 useful presses a second, whoever presses
game.Open(vehicle, OpenBy.Tap);                         // cargo falls out
game.Collect(cargo);                                    // and becomes lettuce
game.Buy("lane_rail");  game.Claim(item);  game.Grow("pigeon1");
game.GoBack();  game.SetOff();                          // ends a run, starts the next one

game.Queue(Lane.Rail, Side.Left);  game.Loose;  game.Rows;  game.Nodes;  game.Truck;  game.Cart;       // what there is to see
game.Opened += (vehicle, by, cargo) => …;  game.LaneOpened += …;  game.Found += …;  game.Story += …;    // what has just happened
```

- **`Content`** holds all words and tables: cargo, vehicles, drivers, signs, the Shell, flowers, citations, messages. **`Balance`** holds all numbers. [Pacing.md](Pacing.md) explains them.
- **`Stats`** works out everything that follows from signs, the Shell, flowers and citations, once after every change.
- **Queues** never grow without end: from the thirteenth vehicle on, newcomers climb onto those that are waiting. A stack of five still drops five things.
- **`Save`** is a list of plain lines that is read without reflection. Unknown lines are kept, broken numbers are repaired. `App` keeps it in Unity's preferences, together with the one before it. On Linux, the first beta of Unity 7 files the preferences of every game under `unknown/unknown`, so there the save is a file of its own in `~/.local/share/there-was-traffic`.
- `Cargo.View` and `Vehicle.View` belong to the world. Cargo without a view is collected at once after loading, because nobody could ever pick it up.

## The street

`Street.Step` moves everything, `Street.Draw` draws it, and `Ink` collects all sprites of a frame into one mesh. A drawing (`Art`) is a list of parts with pivots, so wheels turn, lids open and eyes look around without any animation files. The pictures are packed in pages of drawings with up to 256 colours each. That takes a third of what PNG takes, and `Atlas` unpacks it when the game starts.

`View` decides how much of the street fits, from the shape of the window, the size of the screen and what the interface covers. On a phone held upright the lanes move up and the shop becomes a row of cards.

## Music

The street plays **one tune in seven layers**. All of them run from the start of the run and stay in step to the sample; opening a lane only turns its layer up. `Music.Join` starts a layer that has loaded late at exactly the place the others have reached.

The ending works the other way round: the **score is the clock**. `Finale` has a table with the second of every bar and puts Otto where the music is, so he reaches a kerb on a downbeat however slowly somebody presses. When nobody presses, both wind down together.

## The browser version

A few things that took a while to find out, so that nobody has to find them out again:

- **Sound.** In Safari and Firefox, Unity plays long clips through `<audio>` unless they are set to *Decompress on Load*, and layers started that way drift apart. This Unity version accepts no import settings of its own for the web. That is why the defaults in `Imports.cs` are the ones for browsers, and the other platforms override them.
- **Rounded corners.** UI Toolkit cuts rounded boxes out with the depth buffer, and the page has none. Nothing in the interface may combine `overflow: hidden` with a `border-radius`. Give the child its own radius instead.
- **Memory** never shrinks in a browser, and managed leftovers are only cleared up between two frames. Whatever happens in one go at the start should not leave much behind.
- **JSPI** is switched off in `page.js`, because the beta crashes with it.
- The data file is unpacked by the page, so the game needs no special server settings and works on GitHub Pages.

## Testing

Everything runs without opening a window.

- **`Dev`** (editor, and builds with `TWT_DEV`) puts the game into any state: `Dev.State(lanes, run, vehicles, cargo, "pigeon1:1,…")`. In a test build for the browser the page can give the same orders through `game.SendMessage('Dev', 'Do', 'state 6 9 60')`.
- **`Dev.Robot(speed)`** plays the whole game from the first press to the credits, through every screen, and keeps a diary of anything that does not work.
- **`Film.Shoot("Mayhem")`** films a scene picture by picture with its sound, at a steady sixty a second however long a picture takes. The scenes keep time with the tune, and `art/trailer.py` cuts them together.
