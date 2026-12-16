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
  Assets/Tests/Game      tests of controllers, menus and settings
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

## Touch, mouse, keyboard and controller

`Hands` reads them all and gives what they do the same names: press, open, one step to the left. `Grip` is what the player used last, and the game follows it at once.

- Fingers and the mouse have a place on the screen. They go straight to the street or to the interface.
- A controller and the arrow keys have none. For them there is a **`Glove`** on the street, which picks up what it passes and always knows the nearest vehicle, and in the menus a **`Ring`** that goes from button to button.
- **`MouseGlove`** draws the mouse pointer, because the arrow of the system gets lost in all that traffic. `Street.Presses` and `Street.Took` tell it whether to point, to stay open or to close. The point that counts is the middle of the palm or the tip of the finger, and everything else about the glove moves around it. In return it says how large it is (`Street.Palm`), because whatever its fingers touch is picked up.
- **`Pad`** is the controller. Whatever make it is, its buttons are called A, B, X and Y here. It also sorts out those that Unity only knows as a joystick, which happens on Linux and in some browsers. With several of them, the one in use stays in use until somebody presses something on another.

Whoever uses a mouse must always see exactly one pointer, and `MouseGlove.Who` decides which. The glove needs `Hands.Over`: the game has to be in front and to know where the mouse is. Otherwise, outside the window, behind another program or on a tablet, it is the arrow of the system. What is really on the screen only the system can tell. A Mac shows its arrow over the Dock although the game has hidden it, Windows does so until the first click, and on Linux the game never hears that the mouse has left the window. `Arrow` asks for all of that.

A pointer that the game draws always lags a little behind the hand. `Hands.Follow` therefore asks for the place of the mouse once more right before each frame, which saves about 5 ms, and up to 15 in bad moments.

This is a game in which people hammer on one button. `Hands.Open` therefore lets a menu that comes up in the middle of that wait until the hand has rested for a moment, so that nobody picks a flower or ends a run by accident.

Everything that can be tapped is a `Stop` for the ring. It finds its way by where things are on the screen, so a new button works with a controller without another line of code. A sheet only says where the ring begins, and `Steer` is for the few that need a button of their own. `Ui.Glyph` shows a button's symbol next to something for as long as a controller is in use, and `Ui.KeyGlyph` a key for those who play with the keyboard alone.

`Board` shows one sheet at a time. Only the settings can lie on top of another one, which waits below them.

## The picture

`Board.Measure` decides how big the interface is, from the window, what notches leave of it and the number of dots per inch. The style sheets only know a handful of shapes: `tall`, `low` (a phone on its side), `near` (the round buttons have no room beside Otto) and `snug`. Every sheet has to fit into 350 × 620 interface units when it is tall, 720 × 350 when it is low and 960 × 620 otherwise.

The player can ask for a smaller or bigger interface. That never changes the shape, and nothing grows until it no longer fits: the settings only offer sizes that make a difference on this screen.

`Picture` deals with full screen, resolution and frame rate. A computer gets real resolutions. In full screen they are parts of the display, and the interface keeps its size in all of them. The game remembers the part by itself, because Unity does not on every Mac, and because the next start may be on another display. Phones and browsers keep their resolution, and only the street is drawn with fewer points, so that texts stay sharp. `Settings` are part of the save and survive starting over.

## Music

The street plays **one tune in seven layers**. All of them run from the start of the run and stay in step to the sample; opening a lane only turns its layer up. `Music.Join` starts a layer that has loaded late at exactly the place the others have reached.

The ending works the other way round: the **score is the clock**. `Finale` has a table with the second of every bar and puts Otto where the music is, so he reaches a kerb on a downbeat however slowly somebody presses. When nobody presses, both wind down together.

## The browser version

A few things that took a while to find out, so that nobody has to find them out again:

- **Sound.** In Safari and Firefox, Unity plays long clips through `<audio>` unless they are set to *Decompress on Load*, and layers started that way drift apart. This Unity version accepts no import settings of its own for the web. That is why the defaults in `Imports.cs` are the ones for browsers, and the other platforms override them.
- **Silence.** A browser plays nothing until somebody clicks or presses a key. Unity 7's clock for sounds does not wait for that, so what has been started before comes in somewhere in the middle, and layers of one tune at different places. `Sound.Allowed` asks the page whether anything can be heard yet, and nothing starts before. `page.js` asks for the sound once more when a finger goes up, because Safari on phones does not listen earlier. That clock and the one the music runs on also drift apart, so a layer that joins in later looks where the others are.
- **Rounded corners.** UI Toolkit cuts rounded boxes out with the depth buffer, and the page has none. Nothing in the interface may combine `overflow: hidden` with a `border-radius`. Give the child its own radius instead.
- **Memory** never shrinks in a browser, and managed leftovers are only cleared up between two frames. Whatever happens in one go at the start should not leave much behind.
- **JSPI** is switched off in `page.js`, because the beta crashes with it.
- **Full screen** is the browser's decision, and it only listens right after a click or a key. `Picture` takes back a wish that was refused; otherwise it would come true with some later click. The page asks for the <kbd>Esc</kbd> key, so that it opens the settings here, too. Holding it ends full screen.
- The data file is unpacked by the page, so the game needs no special server settings and works on GitHub Pages.
- **Updates.** GitHub Pages lets a browser keep every file for ten minutes. With the same names in every version, somebody who had just played the last one got its program together with the new data, and the game did not start. So the files in `Build` are named after their content, the page asks for its own script and styles by version, and `tools/site.sh` leaves the files of the last version online for those who still have its page.

## The iPhone version

- **The first seconds.** The launch screen goes away as soon as the app has a window, and Unity 7 opens one before it loads the game. Until the first picture there was only black. `Plugins/iOS/Cover.mm` puts the same launch screen on top of the window, and `Picture` takes it away once the street is there. There are two windows, by the way, and the second one is in front.
- **Frame rate.** Unity 7 ends the app if somebody asks for one before the first picture, so `Picture` waits.

## Testing

Everything runs without opening a window.

- **`Dev`** (editor, and builds with `TWT_DEV`) puts the game into any state: `Dev.State(lanes, run, vehicles, cargo, "pigeon1:1,…")`. In a test build for the browser the page can give the same orders through `game.SendMessage('Dev', 'Do', 'state 6 9 60')`.
- **`Dev.Robot(speed)`** plays the whole game from the first press to the credits, through every screen, and keeps a diary of anything that does not work. `Dev.Robot(speed, true)` does the same with nothing but a controller in its hands.
- **`Dev.Thumbs("a .1; stick 1 0 .5; x+rt .2")`** pretends to be that controller, and also a keyboard, a mouse and a finger: `key Tab .1`, `click .5 .9`, `drag .3 .6 .7 .6 1`, `sweep .3 .6 .7 .6 1`. `rest .3 0` is a controller that has seen better days: its stick stays there when nobody touches it.
- **`Film.Shoot("Mayhem")`** films a scene picture by picture with its sound, at a steady sixty a second however long a picture takes. The scenes keep time with the tune, and `art/trailer.py` cuts them together.
