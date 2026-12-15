# Pacing

It takes 71 minutes to get across the street with one finger on a phone, and 60 at a desk. `tools/sim` measures that. It plays the whole game with simulated people, and the numbers in [`Balance.cs`](../game/Assets/Scripts/Core/Balance.cs) were changed until their games came out close to the targets in section 11 of the [design](Design.md).

## Running it

```sh
dotnet run --project tools/sim -c Release                        # everybody, 20 games each
dotnet run --project tools/sim -c Release -- report 200 Thumb    # one person, 200 games
dotnet run --project tools/sim -c Release -- diary Thumb 5       # one game, event by event
dotnet run --project tools/sim -c Release -- test                # the tests of the rules
dotnet run --project tools/sim -c Release -- test Flower         # only those with this in their name
```

It needs the .NET 10 SDK. The one inside Unity will do: `Unity.app/Contents/Resources/Scripting/DotNetSdk/dotnet`. Two hundred games of everybody take a minute or two. Thumb's game 5 is the same game every time, so whatever is different in a report comes from your change.

The tests are ordinary edit mode tests in `game/Assets/Tests/Core`, so Unity's Test Runner lists them too.

## The people

| | Presses | Hands |
| --- | --- | --- |
| Thumb | 5.5 a second, in bursts | one finger on a phone: presses, opens and collects in turns |
| Holder | holds the button, 8 a second | the same finger |
| Desk | Space, 7 a second | a mouse opens and collects at the same time |
| Slow | 3 a second | one finger, and looks at the shop half as often |
| Clumsy | 3 a second | Slow with slower hands, and overlooks a lot |
| Clicker | a machine, 40 a second | Desk's mouse |

They look at the shop every 25 to 40 seconds, misjudge what to buy, stop to read new things, notice some claims up to a minute late and spend half a minute or more in the Shell. On a phone they reach only the first two vehicles of each queue, at a desk the first five. Their habits are in `tools/sim/Style.cs`.

## Where it stands

Medians of 200 games each. All of them reach the credits.

| | Target | Thumb | Desk | Holder | Slow | Clumsy | Clicker |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Highway | 2:15 | 2:40 | 1:53 | 2:03 | 4:14 | 4:20 | 1:28 |
| First Patience | 3:30 | 3:48 | 2:30 | 2:47 | 5:32 | 6:22 | 1:28 |
| Billboard | 5:00 | 5:45 | 3:56 | 4:34 | 8:20 | 10:05 | 2:51 |
| First time back | 7:30 | 8:32 | 6:57 | 7:08 | 11:50 | 13:40 | 6:11 |
| Milky Way | 1:00:00 | 57:53 | 45:50 | 53:47 | 1:14:25 | 1:22:37 | 33:06 |
| **Credits** | 65 to 75 min | **1:10:52** | **1:00:20** | **1:06:19** | **1:30:12** | **1:38:22** | **48:38** |
| Slowest of 200 | | 1:20:41 | 1:11:37 | 1:14:47 | 1:45:49 | 1:52:23 | 58:24 |
| Then everything else | under 10 min | 1:25 | 1:00 | 1:23 | 1:30 | 1:30 | 1:00 |

"Everything else" is every citation and every flower in full bloom.

### Run by run

Times in brackets: fewer than half of the games got there in that run. A visit to the Shell adds about 40 seconds between runs.

**Thumb**

| Run | Target | Length | Slowest | Patience | Peak lettuce | Highway | Railway | Waterway | Runway | Milky Way |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 7:30 | 8:32 | 11:37 | 20 | 25.1K | 2:40 | (10:03) | | | |
| 2 | 9:00 | 8:27 | 11:36 | 30 | 370K | 0:50 | 5:05 | | | |
| 3 | 8:00 | 9:04 | 14:13 | 75 | 6.86M | 0:18 | 3:38 | 9:13 | | |
| 4 | 10:00 | 10:32 | 13:34 | 218 | 1.77B | 0:17 | 2:09 | 5:25 | 10:08 | |
| 5 | 10:00 | 9:58 | 11:46 | 385 | 92.1B | 0:16 | 1:30 | 3:16 | 5:49 | |
| 6 | 9:00 | 9:40 | 14:49 | 680 | 1.37Qa | 0:06 | 0:43 | 0:48 | 0:54 | 6:17 |
| 7 | 1:30 to 2:00 | 2:11 | 9:57 | 645 | 9.83Qa | 0:05 | 0:09 | 0:13 | 0:16 | 0:19 |
| 8 | 1:30 to 2:00 | 1:45 | 5:20 | 645 | 28Qa | 0:05 | 0:09 | 0:12 | 0:16 | 0:19 |
| 9 | 1:30 to 2:00 | 1:39 | 2:44 | 645 | 102Qa | 0:05 | 0:09 | 0:12 | 0:16 | 0:19 |
| 10 | 1:00 to 2:00 | 1:33 | 2:52 | 645 | 106Qa | 0:06 | 0:10 | 0:13 | 0:17 | 0:19 |

**Desk**

| Run | Target | Length | Slowest | Patience | Peak lettuce | Highway | Railway | Waterway | Runway | Milky Way |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 1 | 7:30 | 6:57 | 9:17 | 20 | 75.5K | 1:53 | 6:58 | | | |
| 2 | 9:00 | 8:16 | 10:39 | 57 | 2.04M | 0:43 | 3:45 | (9:06) | | |
| 3 | 8:00 | 6:59 | 11:27 | 100 | 51.9M | 0:16 | 2:13 | 5:41 | (8:43) | |
| 4 | 10:00 | 8:42 | 10:43 | 235 | 15.1B | 0:16 | 1:31 | 3:26 | 6:39 | (10:13) |
| 5 | 10:00 | 9:15 | 12:11 | 385 | 735B | 0:15 | 0:56 | 2:40 | 4:32 | 8:57 |
| 6 | 9:00 | 7:31 | 13:25 | 655 | 2.23Qa | 0:05 | 0:39 | 0:47 | 0:50 | 4:29 |
| 7 | 1:30 to 2:00 | 1:44 | 10:10 | 645 | 12.3Qa | 0:05 | 0:09 | 0:12 | 0:16 | 0:19 |
| 8 | 1:30 to 2:00 | 1:30 | 2:25 | 645 | 26.2Qa | 0:05 | 0:09 | 0:12 | 0:16 | 0:19 |
| 9 | 1:30 to 2:00 | 1:30 | 2:54 | 645 | 104Qa | 0:05 | 0:09 | 0:12 | 0:16 | 0:19 |
| 10 | 1:00 to 2:00 | 1:32 | 2:35 | 645 | 107Qa | 0:07 | 0:10 | 0:14 | 0:17 | 0:20 |

Holder takes 7:08, 8:27, 8:20, 9:58, 9:35, 9:07, 2:06, 1:44, 1:35 and 1:33. Not everybody needs a tenth run: 131 of Thumb's 200 games have one, 108 of Holder's and 77 of Desk's. A few need an eleventh.

## What we learned

1. **Patience decides how long the game is, lettuce how it feels.** An item can be claimed only once per run, so a run pays only so much Patience, however fast the hands. In the first five runs Desk has three to nine times as much lettuce as Thumb and still reaches the credits only 15% sooner. To make the whole game longer or shorter, change the prices in the Shell.

2. **The next lane has to come within reach when the old ones are claimed empty.** Otherwise nobody waits for it. People turn back with little Patience and play the same short run once more, which makes the game longer and duller. The copies for a claim (`Need`), the traffic on a lane and the price of the next one have to be changed together.

3. **One finger needs accomplices.** From run 4 on, Thumb spends three quarters of the time away from the button, opening, collecting and shopping. Two things make up for that: pigeons peck at least twice as fast once the button is left alone (`PeckAlone`), and the Green Wave takes 45 seconds to fade. Without the first Thumb needs 12 minutes more, without the second 7. Desk hardly notices either.

4. **Keeping a little lettuce turns the last runs into sprints.** With the Glove Compartment, the first look at the shop opens every lane. Without it, runs 7 to 9 take four to six minutes instead of two. How much is kept matters far less, because income doubles every 15 seconds by then: 30% instead of 10% saves one or two minutes in the whole game.

5. **Slow players have to be told when to go back, and not too early.** Otto pats his shell when a run has gathered enough. If he is content with a third less, Slow needs 12 minutes more, because too little Patience buys too little for the way ahead. So what is enough depends on the Patience of all earlier runs, not on the number of the run, and he never pats below three quarters of it.

6. **The tempo is the gap between price and worth.** On the Bikeway a level of Express Couriers makes cargo worth ×1.5 and the next one costs ×4. On the Milky Way it is ×2.7 for ×4.5. Price grows as a power of worth, and that power falls lane by lane from 3.4 to 1.5. This is why income doubles about every 50 seconds at first and about every 20 in run 6.

7. **A new lane delivers at once.** The first vehicle after a lane has opened always takes it. Chance alone could leave an expensive new lane empty for several green lights, which felt like a bad purchase. The length of the game stays the same.

## What one change does

Minutes more or less to the credits, 100 games each.

| Change | Thumb | Desk | Slow |
| --- | --- | --- | --- |
| all shop prices twice as high, except WALK | +16 | +12 | +21 |
| lanes from the Railway on three times dearer | +7 | +5 | +10 |
| all cargo worth half as much again | −7 | −10 | −7 |
| value levels from the Railway on priced as steeply as on the Bikeway | +23 | +21 | +28 |
| nodes 25% dearer | +11 | +7 | +13 |
| nodes 25% cheaper | −10 | −12 | −13 |
| 25% more copies for a claim | +3 | +1 | +4 |
| a fifth more presses per green light | +4 | +3 | +5 |
| pigeons no faster when the button is left alone | +12 | 0 | +17 |
| Green Wave gone after 10 seconds | +7 | −1 | +8 |
| no lettuce kept when going back | +15 | +13 | +20 |
| Otto pats his shell at a third less Patience | +3 | −1 | +12 |

Useful presses are capped at 12 a second. With a cap of 30 the machine is through in 35 minutes instead of 49, and no person gains a second.

## Before you change a number

- Compare 200 games, not 20. The median of 20 games can be a minute off, and the odd very long run does not show up at all.
- Look at `(worst)` and `last` as well as the medians. Somebody will be that unlucky.
- Run the tests. They buy every level of everything, compare the effect with what the sign promised, and let a very slow player play to the end.

Known weak spots:

- Desk is 16% under the target in run 6, and reaches the Milky Way a quarter of an hour early.
- In run 6 about 130 vehicles are waiting on average, more than fit on a screen. A fifth more presses per green light would nearly halve that and make the game 3 to 5 minutes longer.
- The longest stretch of a first run without anything new is about 50 seconds, but over 90 in 9 of Thumb's 200 games, 3 of Desk's and 4 of Holder's. The worst was 130.
- Two of Clumsy's 200 games took longer than 110 minutes.

## Columns of the report

| Column | Meaning |
| --- | --- |
| `length`, `(worst)` | how long the run takes: median, and the slowest game |
| `patience`, `lettuce` | Patience earned in the run, and the most lettuce owned at once |
| `road` to `stars`, `toll1`, `toll2` | when in the run it is opened or bought |
| `empty`, `claims` | when the shop is sold out, and when all 30 items are claimed |
| `double` | seconds in which income doubles |
| `gap`, `max` | seconds between two purchases: median, and the longest of a run |
| `buys`, `cash×`, `cycle` | purchases per look at the shop, lettuce compared with the look before, seconds between two looks |
| `wait`, `crowd` | vehicles waiting: average over the run, and the most in one cycle |
| `press%`, `toll%` | share of income that comes from pressing: whole run, and the cycles right after a new toll booth |
| `last`, `drops` | longest wait for the fifth item of a lane once the other four are ready, and items dropped for a full set compared with the fewest possible |
| `nodes` | node levels bought before the run |
| `back%` | time until the run has earned as much as the whole run before, in % of the length of that run |
