# Style guide for the art

Look at these first. They are the bar, and everything must look drawn by the same hand:
`build/previews/north_star_day.png`, `north_star_night.png`, `north_star_phone.png`, and the code behind them:
`art/src/hero.py` (button, snails, taxi, frog, loot), `art/src/cafe.py`, `art/src/ground.py`. The kit is `art/kit/inkkit.py`; read its header.

## The look

- **2D cartoon, hand-inked.** Thick aubergine contour (never black), thinner inner lines, flat colour, one cool cel shadow at the lower right, a clean white glint at the upper left. The kit does the contour, the inner lines and the cel shadow for you. You supply the drawing.
- **Flat side view.** Things stand on the ground and are seen from the side, with no perspective. The light comes from the upper left.
- **Toy proportions.** Short, tall, round. Wheels, heads and eyes too big; cabins too small. Exaggerate until it is funny, then stop.
- **One idea per drawing.** Each thing has one joke or one memorable detail, large enough to see at game size. Everything else is support.
- **Strong silhouette.** Fill the shape with one flat colour in your head: can you still tell what it is at 90 pixels?
- **Saturated, warm, few colours.** Three main colours per thing plus cream, coal and chrome. Use palette names where you can. Never grey-brown mush.
- **Curves over boxes.** Use `blob`, big corner radii, slight lean and uneven curves. A car built from three perfect rectangles looks like clip art.
- **Big, medium, small.** Every drawing needs one large calm area, a few medium shapes, and only a handful of small accents.

## What goes wrong, and the fix

| Looks like | Fix |
|---|---|
| clip art, stiff | lean it, bend it, vary line lengths, replace rectangles with `blob` or `poly` with different corner radii |
| muddy clump of ink | too many small outlined pieces: use `mark` (no outline) for details under .12 units, and `group()` for overlapping pieces |
| empty, unfinished | add the glint, a second tone band, one seam line, a decal. Look at what the taxi has: belt, seam, handle, lamps, glints |
| unreadable small | fewer, larger shapes; more contrast between neighbours; check the 80 px column of the preview |
| floating parts | make pieces overlap their support by at least .03 |
| detail lost on the ground colour | change the fill so it contrasts with the lane it lives on (bikeway teal, asphalt slate, ballast brown, water blue, runway grey, space indigo) |

## Categories

Sizes are in units. On screen one unit is 60 to 130 pixels.

**Vehicles** (`Art(name, bg=<lane colour>)`): face right, origin on the ground under the middle, 1.5 to 2.5 long, at most 1.75 tall including chimneys and masts. Parts, in this order:
1. `back`: interior and whatever is behind the driver. The game draws the driver right after this part.
2. `body` (hue=True unless the colour is part of the joke): with a `cut` window, or an open seat whose front edge hides the driver's shoulders.
3. `glint` (plain) over the window if there is glass. Keep it narrow so it never covers a face.
4. `lid` with `spin="lid"`, `at` on its hinge: what flies open when the cargo bursts out. Every vehicle has one.
5. `wheel` with `spin="wheel"`, `also=` for the others. Boats have none. Propellers use `spin="prop"`. Things that hover or float get no wheels; the game bobs them.
6. `sign` with `text=True` for anything with words on it.
Anchors: `driver` (x, y of the window sill, scale), `cargo` (where loot bursts out), `smoke` (exhaust, funnel or splash).
Glows: headlamp (`spot`, plus one `beam` pointing forward), tail lamp, windows, anything fun.

**Drivers**: two parts, `idle` and `wow`, same position. Head and shoulders resting on y = 0, shoulders down to -.12, at most .48 wide and .56 tall. Looking to the right. `idle` is bored, sleepy or fed up; `wow` has huge eyes with tiny pupils and an open mouth. Big simple features: at game size the face is 40 pixels.

**Cargo**: `Art(name, sticker=True)`, one part, fits .85 x .85, tilted a little if it is long, bright, instantly readable.

**Buildings**: origin at the middle of the doorstep, 2.4 to 4.2 wide, 2.8 to 4.4 tall, parts `main`, optional extras, and `lit` (lit=True, plain=True) with glowing windows; glows for them. Same construction as the café, different silhouette and colour for each.

**Icons**: inside a 1 x 1 box centred on (0,0), readable at 36 pixels, two or three colours.

**Effects**: small `plain` shapes without ink unless asked; white when the game should tint them.

## How to work

1. Write `art/src/<your file>.py`. Only touch your own file. Do not change the kit; if you need a helper, define it in your file. No git commands.
2. Run it: `art/.venv/bin/python art/src/<file>.py [names…]`. It takes about a second.
3. **Look at `build/previews/<name>.png` every time**: large, then 80 px and 120 px per unit, then night. Compare with the taxi and Otto.
4. Redraw what is weak. Expect three to six rounds per drawing. Finished means you would be proud to see it on the store page.
5. End the file with `if __name__ == "__main__": draw(…all…, sheet="sheet_<file>")` and look at the sheet to check that the family belongs together.
