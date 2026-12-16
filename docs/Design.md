# There Was Traffic: design

A 2D cartoon incremental game. Otto, a snail, is late for a date at Café Lento, across the street. You have the crosswalk button.
The joke that drives everything: every improvement you buy puts another road between him and the café.

**Rules for everyone**

- Everything is original: names, jokes, art, sound, code. Nothing from other games.
- The voice is dry, warm and short. Objects and officials speak plainly about absurd things. Never mean, never random for its own sake.
- 2D cartoon with ink outlines. See `Style.md`.
- It must feel good within ten seconds, on a phone held upright, a phone on its side, and a desktop.

## 1. The loop

1. **Press** the button (tap it, Space or any key, or hold). Each press fills the signal.
2. **Green light.** Traffic pulls up at the crossing and waits in its lane, from both sides.
3. **Tap a vehicle.** The driver is startled, it honks, the lid flies up and cargo tumbles onto the road. The vehicle drives off and the queue moves up.
4. **Collect the cargo** for **Lettuce**.
5. **Spend lettuce** in **Roadworks**. Back to 1.

One turn of this loop takes 30 to 45 seconds. Pressing builds tension, sweeping the road pays it out in one burst, shopping turns it into power.

## 2. The lanes

Each is a "way", opened in the shop. Opening one is an event: barriers, a crew of moles, dust, and the café hops back to make room.

| # | Lane | id | Vehicles (id) | Time of day |
|---|---|---|---|---|
| 1 | Bikeway | `bike` | Cargo Bike `cargo_bike`, Scooter `scooter`, Bike & Trailer `bike_trailer` | bright afternoon |
| 2 | Highway | `road` | Taxi `taxi`, Hatchback `hatchback`, Delivery Van `van` | golden hour |
| 3 | Railway | `rail` | Steam Engine `steam_engine`, Tram `tram`, Mine Cart `mine_cart` | sunset |
| 4 | Waterway | `water` | Tugboat `tugboat`, Swan Boat `swan_boat`, Barge `barge` | dusk |
| 5 | Runway | `runway` | Propeller Plane `prop_plane`, Little Jet `jet`, Blimp `blimp` | night |
| 6 | Milky Way | `stars` | Rocket `rocket`, Flying Saucer `ufo`, Moon Buggy `moon_buggy` | deep night, aurora |

Drivers are animals, picked at random and shown in the window: frog, dog, hamster, duck, sheep, bear, fox, raccoon, penguin, owl, plus an alien and an astronaut mouse in the Milky Way. Each has two faces: `idle` (bored, waiting) and `wow` (startled).

## 3. Cargo (the Lost & Found)

Five per lane. First find ever shows a luggage tag with the picture, the name and the line.

| Lane | id | Name | Line |
|---|---|---|---|
| bike | `baguette` | Baguette | One end is missing. Nobody saw anything. |
| bike | `bike_bell` | Bike Bell | Ding. That's the whole item. |
| bike | `newspaper` | Newspaper | Headline: ROAD STILL THERE. |
| bike | `lunchbox` | Lunchbox | Contains one olive. Somebody was looking forward to it. |
| bike | `helmet` | Helmet | Fits a melon perfectly. Ask the melon. |
| road | `traffic_cone` | Traffic Cone | Technically, you're the one blocking the road now. |
| road | `fuzzy_dice` | Fuzzy Dice | You rolled soft. |
| road | `spare_tire` | Spare Tire | It was spare. Now somebody's walking. |
| road | `coffee` | Takeaway Coffee | Somebody called "Kriss" wants this back. |
| road | `air_freshener` | Air Freshener | Scent: New Snail. |
| rail | `suitcase` | Suitcase | Stickers from eleven places, all with better traffic. |
| rail | `pocket_watch` | Pocket Watch | Runs slow. We like it. |
| rail | `whistle` | Conductor's Whistle | Extremely loud. Nobody moved. |
| rail | `coal` | Lump of Coal | Either fuel or feedback. |
| rail | `ticket` | Return Ticket | Valid yesterday. |
| water | `anchor` | Anchor | Explains the speed. |
| water | `rubber_duck` | Rubber Duck | He's the captain. Don't make it weird. |
| water | `bottle` | Message in a Bottle | "Running late. Strong current. Start without me." |
| water | `life_ring` | Life Ring | A doughnut for emergencies. |
| water | `crab` | Crab | Not cargo. This is just his stop. |
| runway | `peanuts` | Bag of Peanuts | Contains one (1) peanut. |
| runway | `neck_pillow` | Neck Pillow | Snails don't have necks. He loves it. |
| runway | `black_box` | Black Box | It's orange. Don't ask. |
| runway | `pilot_hat` | Pilot's Hat | Confidence, in hat form. |
| runway | `perfume` | Duty-Free Perfume | Notes of kerosene and hope. |
| stars | `moon_rock` | Moon Rock | A rock with a very good story. |
| stars | `space_helmet` | Space Helmet | Please breathe on the inside only. |
| stars | `alien_ticket` | Alien Parking Ticket | Issued 4,000 years ago. Still unpaid. |
| stars | `star_jar` | Jar of Stars | Don't shake it. They were asleep. |
| stars | `tiny_planet` | Tiny Planet | Somebody lives there. They're late too. |

**Claims.** Collect enough copies of one item in a run and it can be claimed for **Patience**, the prestige currency. Copies needed and payouts are per lane and reset every run; a small bonus is paid the first time an item is ever found. Patience never comes from lettuce. Show progress on the tile itself ("7/8"), and protect the unlucky item: when one item lags behind its lane, its odds rise.

## 4. Roadworks (the shop)

Prices and effects live in `Core/Balance.cs`. Rows appear when they become relevant and disappear when finished. Never more than about six visible.

| id | Row | Levels | What it does | Line |
|---|---|---|---|---|
| `wait1..3` | Shorter Wait I, II, III | 5, 2, 1 | fewer presses per green light | We have moved the decimal point on patience. |
| `rush1..3` | Rush Minute, Rush Hour, Rush Year | 1 each | 2, 3, 4 vehicles per green light | Studies show more traffic causes more traffic. |
| `val_bike` | Express Couriers | 7 | Bikeway cargo is worth more | Faster bikes, longer baguettes. |
| `lane_road` | Highway | 5 | opens it, then more of its traffic | Two lanes of pure progress. |
| `val_road` | Premium Unleaded | 7 | Highway cargo is worth more | The cones are artisanal now. |
| `billboard` | Billboard | 3 | + value for every different item found this run | "YOUR LOST PROPERTY HERE." |
| `lane_rail` | Railway | 5 | opens it, then more | Runs through the middle of everything. |
| `val_rail` | First Class | 7 | Railway cargo is worth more | The coal has a doily. |
| `toll1` | Toll Booth | 1 | every press pays | Exact change only. |
| `lane_water` | Waterway | 5 | opens it, then more | We flooded it on purpose. |
| `val_water` | Deeper Pockets | 7 | Waterway cargo is worth more | The crab negotiates. |
| `toll2` | Toll Plaza | 1 | every press pays a lot | Now with a gift shop. |
| `lane_runway` | Runway | 5 | opens it, then more | Please return your seats to the upright position. |
| `val_runway` | Duty Free | 7 | Runway cargo is worth more | Not free. |
| `lane_stars` | Milky Way | 5 | opens it, then more | Council approved it. They did not look up. |
| `val_stars` | Star Quality | 7 | Milky Way cargo is worth more | Five stars. One of them is yours. |
| `walk` | WALK | 1 | the ending. Only after the last Shell node | You may cross. |

The price of WALK is printed on the button from the very first minute: "WALK: 100,000,000,000,000,000 LETTUCE".

## 5. Go back for it (prestige)

Otto pats his shell: he has forgotten something. He tucks in and rolls home; the lanes roll up behind him like carpet, a cartoon iris closes on his face, and **the Shell** opens. When he returns, he has the thing with him, it's the next season, and his shell has one more whorl of stripes.

| Run | He went back for | Seen on him | Season after |
|---|---|---|---|
| 1→2 | his bow tie | bow tie | summer |
| 2→3 | flowers for her | small bouquet | autumn |
| 3→4 | his glasses ("I've been waving at a bollard.") | round glasses | winter |
| 4→5 | an umbrella, in case | folded umbrella on the shell | spring |
| 5→6 | to check the oven. It was off. | oven mitt on the tail | summer |
| 6→7 | the cake. Since the oven was on now. | cake box on the shell | autumn |
| 7→8 | breath mints (garlic lettuce) | little tin | winter |
| 8→9 | new flowers. The old ones wilted. It's been a while. | big bouquet | spring |
| 9→10 | nothing. He just needed a minute. | he stands a bit taller | summer |
| 10→ | he's ready | | |

Run 1 starts in spring, without a bow tie.

## 6. The Shell (skill tree)

Nodes sit along a growing spiral, from the centre outwards, and only neighbours of owned nodes are visible. Ids, costs and effects live in `Core/Balance.cs`. Every visit should buy four to six levels, at least one of which changes how the game plays.

| id | Name | Levels | Effect |
|---|---|---|---|
| `whorl1` | First Whorl | 1 | all cargo ×3 (the root) |
| `look` | Look Both Ways | 1 | vehicles open when you pass over them |
| `tail` | Tailgaters | 2 | an opened vehicle may bring another one |
| `lucky` | Good Manners | 2 | a press may count twice |
| `paint` | Wet Paint | 1 | a puddle of paint: vehicles that splash through are worth ×3 |
| `paint2` | Bigger Puddle | 2 | more vehicles get splashed |
| `scenic_road` `scenic_rail` `scenic_water` `scenic_runway` `scenic_stars` | Scenic Route: … | 1 each | more traffic from that lane |
| `pigeon1..4` | Pigeon, Second Pigeon, Third Pigeon, Committee of Pigeons | 1 each | a pigeon pecks the button |
| `coffee` | Coffee for Pigeons | 2 | they peck faster |
| `reach` | Wide Load | 3 | bigger reach for opening and collecting |
| `cart` | Flower Cart | 1 | the florist sets up on the pavement |
| `cart2` | Regular Customer | 2 | flowers cost less |
| `wave` | Green Wave | 2 | keep pressing and presses count ×2, then ×3 |
| `foot` | Lead Foot | 2 | some presses are stomps and count ×4 |
| `foot2` | Heavier Foot | 1 | stomps count ×8 |
| `sweep` | Street Sweeper | 1 | a little sweeper collects cargo by itself |
| `mole` | Mole on the Inside | 2 | a mole opens vehicles from below |
| `whorl2` | Second Whorl | 1 | all cargo ×2 again |
| `toll` | Toll Pass | 2 | start with the toll booth, and it pays far more |
| `glove` | Glove Compartment | 1 | keep 10% of your lettuce when you go back |
| `idle` | Already Idling | 1 | a few vehicles are waiting when you set off |
| `carpool` | Carpool | 1 | long queues arrive stacked on each other's roofs, with a bonus |
| `bender` | Fender Bender | 2 | opening one vehicle may open its neighbours |
| `sink` | Sinkhole | 1 | swallowed vehicles come back carrying ×10 |
| `right` | Right of Way | 1 | the last node, at the mouth of the shell. WALK goes on sale |

## 7. Everything else on the street

- **Ice Cream Truck.** Crosses now and then with a jingle. Tap it: Pistachio (presses count double for 10 s), Strawberry (the next 12 vehicles arrive painted) or Vanilla (a heap of lettuce worth about 20 s of income).
- **Flower Cart.** A tortoise called Mabel sells flowers. She shows three; you choose one by its petals, then pluck: "loves me, loves me not". An odd number of petals means she loves him: the flower is in **full bloom** and its perk doubles. Counting beats luck. A missing flower always turns up within three visits. Flowers are permanent and join Otto's bouquet.
- **Citations.** Achievements, written as traffic tickets. Each is worth +2% cargo value for ever.

### Flowers

| id | Name | Line | Perk (doubled in full bloom) |
|---|---|---|---|
| `daisy` | Daisy | The classic choice for this sort of decision. | all cargo +10% |
| `tulip` | Tulip | Stands up straight. Judges you for not. | Highway cargo +15% |
| `sunflower` | Sunflower | Follows the sun. Late for everything. | ice cream truck 20% more often |
| `rose` | Rose | Ow. | stomp chance +2% |
| `forget_me_not` | Forget-Me-Not | He forgot it twice. | keep 2% more lettuce when going back |
| `dandelion` | Dandelion | Make a wish. He wished for a bus lane. | tailgater chance +3% |
| `cactus` | Cactus | Low maintenance. High risk. | every 100th press counts ×25 |
| `broccoli` | Broccoli | Technically a flower. | all cargo +10% |
| `cauliflower` | Cauliflower | Formal broccoli. | Railway cargo +15% |
| `flytrap` | Venus Flytrap | Keep it away from the lettuce. | pigeons peck 10% faster |
| `plastic` | Plastic Flower | Will outlive us all. | Green Wave fades 15% slower |
| `lavender` | Lavender | Calm, in stem form. | every claim pays +1 Patience |
| `bluebell` | Bluebell | Rings when nobody is listening. | fender bender chance +2% |
| `water_lily` | Water Lily | Came with its own lane. | Waterway cargo +15% |

### Citations

| id | Offence | For |
|---|---|---|
| `c_press1` | Loitering | 100 presses |
| `c_press2` | Repeat Offender | 1,000 presses |
| `c_press3` | Button Abuse | 10,000 presses |
| `c_open1` | Rubbernecking | open 100 vehicles |
| `c_open2` | Obstructing Traffic | open 2,000 vehicles |
| `c_back1` | Illegal U-Turn | go back for something |
| `c_back2` | Frequent U-Turns | go back five times |
| `c_book` | Finders Keepers | find all 30 kinds of cargo |
| `c_litter` | Littering | 30 items lying on the road at once |
| `c_jam` | Blocking the Box | 40 vehicles waiting at once |
| `c_wave` | Failure to Yield | hold a full Green Wave for 20 seconds |
| `c_paint` | Fresh Paint | open 50 painted vehicles |
| `c_idle` | Idling | touch nothing for 60 seconds |
| `c_pigeon` | Feeding the Pigeons | have four pigeons at work |
| `c_ice` | Brain Freeze | catch 10 ice cream trucks |
| `c_bloom` | Petal to the Metal | three flowers in full bloom |
| `c_bouquet` | Over-Florist | own all 14 flowers |
| `c_toll` | Toll Fraud | earn a billion lettuce from pressing |
| `c_speed` | Speeding | reach the Milky Way within 2 minutes of setting off |
| `c_stack` | Double Parking | open a stack of five |
| `c_lettuce` | Possession of Salad | hold a quadrillion lettuce |
| `c_walk` | Jaywalking | cross the road |

## 8. The story, in text messages

A phone slides in at the edge with one or two short bubbles, never blocking play. The player should slowly suspect that Rhoda is late as well.

| When | Messages |
|---|---|
| start | **Otto:** On my way! **Rhoda:** No hurry, honestly |
| first lettuce | **Otto:** Just at the crossing. Five minutes |
| Highway opens | **Otto:** Tiny delay. There's a road here now? **Rhoda:** Roads happen |
| first claim | **Rhoda:** Take your time. Really |
| before go back 1 | **Otto:** Quick question. Is it a bow tie sort of place **Rhoda:** It's a soup sort of place |
| Railway opens | **Otto:** Do you remember there being a railway **Rhoda:** You'd think I'd have noticed |
| go back 2 | **Otto:** Back in a second. Don't look out the window **Rhoda:** I can't see a window from here |
| Waterway opens | **Otto:** How do you feel about boats **Rhoda:** In general, or right now |
| go back 3 | **Otto:** I've been waving at you for ten minutes. It's a bollard **Rhoda:** Did it wave back |
| go back 4 | **Otto:** It might rain **Rhoda:** It might |
| Runway opens | **Otto:** If you can hear a plane, I'm right behind it **Rhoda:** Ha. Same |
| go back 5 | **Otto:** Had to check the oven **Rhoda:** Was it off **Otto:** It was off |
| Milky Way opens | **Otto:** You won't believe what's between us **Rhoda:** Try me **Otto:** The galaxy **Rhoda:** …small world |
| go back 6 | **Otto:** It was off, so I turned it on and made a cake **Rhoda:** That's the best reason anyone's ever been late |
| go back 7 | **Otto:** Unrelated question. How do you feel about garlic **Rhoda:** Two minutes, I have to go back for something too |
| go back 8 | **Otto:** The flowers wilted. Getting new flowers **Rhoda:** You got me flowers? **Otto:** No |
| go back 9 | **Otto:** I didn't forget anything this time. I just went home for a minute **Rhoda:** I know. Me too |
| WALK on sale | **Otto:** I think this is it **Rhoda:** I can see the door |

**The ending.** Buying WALK stops everything: the jam falls silent, the dome turns green and shows a walking snail. The player presses, slowly, and each press moves Otto a little across all six lanes while every driver watches. The sun comes up. He reaches the table. Rhoda arrives from the other side at the same moment.

> **Otto:** Sorry I'm late. There was traffic.
> **Rhoda:** I just got here.

The view pulls back past the café roof: behind it are six more lanes, another crossing and a blue button. Her side of the street. Credits roll up the road signs. Then Rhoda: "My place is just across the street", and free play continues with both of them at the kerb.

## 9. The button's display

A 5×7 dot display, capitals only, about 12 characters visible, longer lines scroll.

- Teaching: `PRESS` · `AGAIN` · `GOOD. MORE.` · `TAP THE BIKE` · `PICK IT UP` · `NOW SPEND IT`
- The same with a controller: `PRESS A` · `AGAIN` · `GOOD. MORE.` · `OPEN IT WITH X` · `PICK IT UP` · `SPEND IT WITH Y`. With the keyboard alone: `PRESS SPACE` · `AGAIN` · `GOOD. MORE.` · `OPEN IT WITH TAB` · `PICK IT UP` · `SPEND IT WITH 1`
- After ten single presses in a row: `OR HOLD IT`, with a controller `OR HOLD A`, with the keyboard `OR HOLD SPACE`
- Idle: `WAIT` · `WAIT, BUT NICELY` · `YOUR PRESS HAS BEEN NOTED` · `PRESSING HARDER DOES NOT HELP` · `(IT HELPS)` · `THANK YOU FOR HOLDING` · `YOU ARE NUMBER 1 IN THE QUEUE` · `THE QUEUE IS YOU` · `THIS BUTTON IS CONNECTED` · `WE CHECKED` · `LOOK BOTH WAYS. THEN LOOK AGAIN` · `A SNAIL IS NOT A VEHICLE` · `ESTIMATED WAIT: YES` · `PLEASE DO NOT FEED THE PIGEONS` · `THE PIGEONS WORK HERE` · `WALK: 100,000,000,000,000,000 LETTUCE`
- After a green light: `GREEN! SORT OF` · `TRAFFIC!` · `HERE THEY COME` · `NOT YET THOUGH`
- Night: `NIGHT RATE APPLIES` · `THE STARS ARE A CROSSING TOO`

## 10. Screen

- **Landscape:** street fills the screen, Roadworks is a panel of road signs on the right that can be folded away; lettuce and patience top left; book, flowers, citations and the Shell as round buttons bottom left; settings top right.
- **Portrait:** lettuce on top, street in the middle, button at thumb height, a strip of upgrade cards along the bottom, round buttons beside the crosswalk button.
- The crosswalk button is always at the bottom centre of the street and always the same size on screen. The crossing runs straight up from it to the café door.
- When a lane's queue is longer than the screen, a small sign at the edge shows how many are waiting beyond it.

## 11. Pacing targets

Tuned for one person tapping 5 to 6 times a second, or holding (8 presses a second). Useful input is capped at 12 a second.

- First vehicle by 20 s, first lettuce by 30 s, first upgrade by 35 s. Then something new every 15 to 35 s until about 3:30.
- Highway at about 2:15, first Patience at about 3:30, Billboard at about 5:00, first go back at about 7:30.
- Run lengths: 7.5, 9, 8, 10, 10, 9 minutes, three sprints of 1.5 to 2 minutes, a last run of 1 to 2 minutes, then the ending. 65 to 75 minutes to the credits.
- Income doubles every 45 to 60 s in runs 1 and 2, every 30 s in runs 3 to 5, every 20 s in run 6. Cash grows ×2 to ×6 per cycle; each shop visit buys two to five things.
- A run returns to the previous frontier in 60% of the time at first, 30% by run 6. From run 6 the old shop can be rebought in ten seconds by holding.
- Patience earned per run: about 15, 40, 80, 200, 370, 650, then capped at about 640.
- Milky Way first opens about 60 minutes in. A completionist needs at most ten extra minutes.
