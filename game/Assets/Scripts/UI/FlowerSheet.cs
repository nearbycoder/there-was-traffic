using UnityEngine;
using UnityEngine.UIElements;
using Pointer = UnityEngine.UIElements.PointerType;

namespace Traffic;

/// <summary>Mabel's flower cart from close by, and Otto's bouquet: pay, choose one flower of three, and pluck it petal by petal.</summary>
public sealed class FlowerSheet : Sheet
{
    const string first = "Hello, dear. Somebody special? No rush.", soldOut = "That's all of them, dear. Now go and give them to her.";
    static readonly string[]
        hello = { "Take your time. I've got two hundred years of it.", "They're all fresh. I watched them grow. Most of it.", "Back already? Or is it spring again?" },
        dear = { "I'll keep them wet for you.", "No hurry. They're not in a hurry either." },
        choose = { "Pick one, dear. Have a proper look first.", "One of these. Don't rush. I never have." },
        pluck = { "Go on, then.", "Gently. It's only a flower." },
        loves = { "There. I had a feeling.", "Well, look at that." },
        lovesNot = { "That's just one flower's opinion.", "What do flowers know, dear. Keep it anyway." },
        again = { "You've got that one already. Now it has company.", "Same again. Nothing wrong with a favourite." },
        bye = { "Come back soon. Or late. I'll be here.", "Mind how you go, dear. Slowly." };

    /// <summary>One bucket, with what is in it and what belongs to it.</summary>
    sealed class Pot { public FlowerPlant Plant; public Offer Offer; public Spring Rise; public float Wait, X; public VisualElement Hit, Pick, Card, Flag; public FlowerCanvas Leaves, Bucket; public Label Name, Perk, Have; }

    readonly Pot[] pots = { new(), new(), new() }; readonly FlowerCanvas[] shine = new FlowerCanvas[3];
    readonly FlowerBed bed = new(); readonly FlowerBunch bunch = new(); readonly FlowerStage stage = new();
    FlowerCanvas sky, cloud, snail, posts, shelf, counter, niche, awning, tail, slate;
    VisualElement cart, sign, cross, mabel, idle, happy, bubble, go, goIcon, purse, note, lack, lackFill; Label says, goPrice, has, lackWords, noteName, noteLine;
    bool choosing, smiling, repeated, calm; int chosen = -1, nudged, letters, speech; float time, drift, look, smile, nudge, landing, stand, size, shown, eaves, zoom = 1;
    Vector2 mouth, wind, alcove; Spring nod = new(0); string said = "";

    public override bool CanClose => !stage.Busy;

    public override void Build()
    {
        Root.styleSheets.Add(Resources.Load<StyleSheet>("UI/flowers"));
        var veil = Ui.Box("fl-veil").Solid(); veil.RegisterCallback<ClickEvent>(e => Leave());
        Root.With(veil, cart = Ui.Box("fl-cart"), cross = Cross("fl-cross", "fl-cross-pic", Leave)); Scenery(); Controls(); cart.Add(stage);
        stage.Glitter = Board.Glitter; stage.Goal = bunch.Place; stage.Decided += Judged; stage.Arrived += Planted; Board.Resized += Lay; Lay();
    }

    /// <summary>The cart from back to front, from the evening sky to the awning.</summary>
    void Scenery()
    {
        cart.Add(sky = new FlowerCanvas("fl-sky", FlowerStall.Sky).Solid().With(cloud = new FlowerCanvas(null, FlowerStall.Cloud), snail = new FlowerCanvas(null, FlowerStall.SnailCloud)));
        for (int i = 0; i < 3; i++) { int lamps = i; cart.Add(shine[i] = new FlowerCanvas(null, (p, w, h, k) => FlowerStall.Shine(p, w, k, eaves, lamps))); }
        cart.Add(posts = new FlowerCanvas(null, (p, w, h, k) => FlowerStall.Posts(p, w, h, k, eaves)));
        cart.Add(mabel = Ui.Box("fl-mabel", idle = Ui.Pic("mabel.idle", "fl-canvas"), happy = Ui.Pic("mabel.happy", "fl-canvas")));
        cart.Add(shelf = new FlowerCanvas(null, FlowerStall.Shelf));
        foreach (var p in pots) cart.Add(p.Leaves = new FlowerCanvas("fl-standing", FlowerStall.Leaves));
        cart.With(bed, counter = new FlowerCanvas(null, FlowerStall.Counter).Solid());
        cart.Add(slate = new FlowerCanvas("fl-slate", FlowerStall.Slate).With(Ui.Text("No refunds.\nNo rush.", "h fl-slate-words")));
        foreach (var p in pots) cart.Add(p.Bucket = new FlowerCanvas("fl-standing", FlowerStall.Bucket).With(p.Flag = Ui.Pic("fr_flag", "fl-flag")));
        cart.With(niche = new FlowerCanvas(null, (p, w, h, k) => FlowerStall.Niche(p, w, h, k, alcove)), bunch, bunch.Plate);
        foreach (var p in pots) cart.Add(p.Card = Ui.Box("fl-card", p.Name = Ui.Text("", "h fl-card-name"), p.Perk = Ui.Text("", "fl-card-perk"), p.Have = Ui.Text("", "fl-card-have")).Frame("fr_card"));
        cart.Add(awning = new FlowerCanvas("fl-awning", FlowerStall.Awning).Solid());
        cart.Add(sign = Ui.Box("fl-sign", Ui.Pic("ic_flower", "fl-sign-icon"), Ui.Text("Mabel's", "h fl-sign-name")).Frame("fr_dark"));
    }

    /// <summary>What talks, what counts and what can be pressed.</summary>
    void Controls()
    {
        cart.Add(purse = Ui.Box("fl-purse", Ui.Pic("ic_lettuce", "fl-purse-icon"), has = Ui.Text("", "h fl-purse-number")).Frame("fr_pill"));
        cart.Add(bubble = Ui.Box("fl-bubble", tail = new FlowerCanvas(null, (p, w, h, k) => FlowerStall.Bubble(p, w, h, k, mouth - bubble.layout.position)), says = Ui.Text("", "fl-says")));
        for (int i = 0; i < 3; i++)
        {
            cart.Add(pots[i].Hit = Ui.Box("fl-hit", pots[i].Pick = Ui.Box("fl-pick", Ui.Text("This one", "h btn-text"), Ui.Glyph("pad_a", "glyph-go")).Frame("fr_yellow")).Solid()); Listen(pots[i].Hit, i);
        }
        cart.Add(lack = Ui.Box("fl-lack", lackFill = Ui.Box("fl-lack-fill"), lackWords = Ui.Text("", "fl-lack-words")));
        cart.Add(go = Ui.Button("fr_yellow", "fl-go", Visit, Ui.Text("Have a look", "h fl-go-words"), goIcon = Ui.Pic("ic_lettuce", "fl-go-icon"), goPrice = Ui.Text("", "h fl-go-number")));
        cart.Add(note = Ui.Box("fl-note", noteName = Ui.Text("", "h fl-note-name"), noteLine = Ui.Text("", "fl-note-line")).Frame("fr_card"));
    }

    void Leave() { if (CanClose) Board.Close(); }

    // ---- where everything is ---------------------------------------------------------------------

    /// <summary>
    /// The cart is drawn on a canvas of its own that is zoomed to fit, so that small screens get the same picture with smaller words.
    /// Wide: Mabel, her flowers and the bouquet side by side. Tall: one above the other, like a kiosk; on short screens the bouquet stands beside its plate.
    /// </summary>
    void Lay()
    {
        float w = Board.Width, h = Board.Height; bool tall = Board.Tall, low = Board.Low;
        zoom = tall ? Mathf.Min(w / 430, h / 790) : low ? Mathf.Min(h / 430, w / 800) : Mathf.Min(h / 900, w / 1480); w /= zoom; h /= zoom; bool squat = tall && h < 918;
        cart.style.width = w; cart.style.height = h; cart.style.scale = new Scale(new Vector2(zoom, zoom)); stage.Zoom = zoom;

        // d: size of the details. board: upper edge of the counter. middle, gap: where the second flower stands, and from one to the next.
        // mid, one, line: where the bouquet stands, the size of a flower in it, and how many letters fit in a line of its plate.
        const float beyond = 200; float d, left, wide, board, middle, gap, cardY, cardW, cardH, mid, one, line;
        Vector2 bucket; Rect person, call, plate, heads, cone, rule = default; Vector3 talk, money;
        if (tall)
        {
            d = .66f; left = 0; wide = w; eaves = 66; board = 443; speech = 25;
            middle = w / 2; gap = Mathf.Min(w / 3.1f, 160); size = 103; bucket = new(88, 80); cardY = board + 26; cardW = gap - 6; cardH = 96;
            person = new(w / 2 - 207, 74, 158, 151); talk = new(person.x + 160, 190, w - person.x - 172); call = new(148, board + 30, w - 160, 64); money = new(call.x - 8, board + 38, 48);
            float from = cardY + cardH + 12, room = h - from;
            if (squat)
            {
                float high = Mathf.Min(room - 34, 168), half = Mathf.Min(w * .26f - 34, 116);
                mid = w * .72f; one = 45; plate = new(22, from + 4 + (room - high) / 2, w * .44f - 22, high); line = (plate.width - 29) / 6.5f;
                cone = new(mid - 31, h - 78, 62, 66); heads = new(mid - half, from + 48, half * 2, cone.y - 70 - from);
            }
            else
            {
                mid = w / 2; one = 56; plate = new(20, from + 12, w - 40, 70); line = (plate.width - 124) / 5.75f;
                cone = new(mid - 38, h - 94, 76, 82); heads = new(mid - 160, plate.yMax + 52, 320, cone.y - 80 - plate.yMax);
            }
            alcove = new(mid - 4, h - 16 - from); niche.Put(new Rect(4, from, w - 8, room + beyond), .86f);
            stage.Lay(new(w / 2, h * .47f), 158, new(w / 2, h * .285f), 0, 50, new(w / 2 - 165, Mathf.Max(h * .225f, 192), 330, squat ? 114 : 130), new(w / 2 - 180, h * .655f, 360, 240), new(w / 2 - 20, person.center.y, 250));
        }
        else if (low)
        {
            d = .62f; wide = Mathf.Min(w, 1040); left = (w - wide) / 2; eaves = 34; board = h - 124; speech = 23;
            middle = left + wide * .452f; gap = Mathf.Min(wide * .151f, 146); size = 99; bucket = new(84, 76); cardY = board + 25; cardW = gap - 6; cardH = 94;
            person = new(left + wide * .015f, board - 160, 176, 169); talk = new(left + 12, board - 170, 216); if (wide > 900) rule = new(left + 26, board + 20, 142, 90);
            call = new(middle - 100, board + 33, 250, 56); money = new(call.x - 12, board + 38, 44); float half = Mathf.Min(wide * .152f, 146);
            mid = left + wide * .832f; one = 47; plate = new(mid - half, cardY, half * 2, cardH); line = (plate.width - 30) / 5.6f;
            cone = new(mid - 39, board - 90, 78, 96); heads = new(mid - half * .74f, Mathf.Max(eaves + 46, cone.y - 163), half * 1.48f, 106);
            stage.Lay(new(w * .5f, h * .46f), 108, new(w * .5f + 246, h * .42f), 0, 38, new(w * .5f - 130, 6, 260, 104), new(w * .63f, h * .5f - 108, 290, 220), new(person.center.x, person.y + 20, 230));
        }
        else
        {
            float spare = h - 900; d = 1; wide = Mathf.Min(w, 1640); left = (w - wide) / 2; eaves = 112 + spare * .24f; board = h - 250 - spare * .30f; speech = 27;
            middle = left + wide * .475f; gap = wide * .134f; size = 176; bucket = new(138, 122); cardY = board + 64 + spare * .06f; cardW = gap - 12; cardH = 136;
            person = new(left + wide * .035f, board - 330, 360, 344); talk = new(person.x + 14, board - 348, 356); rule = new(left + 56, cardY - 10, 236, 160);
            call = new(middle - 170, cardY + 14, 400, 92); money = new(call.x - 22, call.y + 12, 62);
            mid = left + wide * .83f; one = 82; plate = new(mid - 214, cardY, 428, cardH); line = (plate.width - 155) / 7.8f;
            cone = new(mid - 66, board - 160, 132, 166); heads = new(mid - 180, board - 450, 360, 212);
            stage.Lay(new(w / 2, h * .48f), 222, new(w / 2 + 10, h * .48f - 250), 170, 72, new(w / 2 - 240, h * .48f - 406, 480, 206), new(w / 2 - 230, h - 322, 460, 286), new(person.center.x + 70, person.y + 60, 400));
        }

        // Where there is street to be seen beside the cart, the evening ends behind its posts.
        float edge = left > 1 ? 26 * d : 0; sky.Put(new Rect(left + edge, -beyond, wide - 2 * edge, board + beyond + 20), d); wind = new(wide, 190 * d);
        cloud.Put(new Rect(-wind.y, beyond + eaves + 150 * d, wind.y, 74 * d), d); snail.Put(new Rect(-wind.y, beyond + eaves + 236 * d, 168 * d, 84 * d), d);
        shelf.Put(new Rect(left, person.yMax - 10, wide, board - person.yMax + 30), d); counter.Put(new Rect(left - 8 * d, board, wide + 16 * d, h - board + beyond), d); slate.Put(rule, d);
        awning.Put(new Rect(left - 10 * d, -beyond, wide + 20 * d, beyond + eaves + 4 * d), d); eaves += beyond;
        var front = new Rect(left, -beyond, wide, board + beyond); posts.Put(front, d); foreach (var s in shine) s.Put(front, d);
        foreach (var e in new[] { cloud, snail }) e.Visible(!tall); foreach (var e in new[] { niche, shelf }) e.Visible(tall); slate.Visible(rule.width > 0);

        mabel.Put(person); mouth = new Vector2(person.x + person.width * .74f, person.y + person.height * .52f); bubble.style.left = talk.x; bubble.style.bottom = h - talk.y; bubble.style.maxWidth = talk.z; tail.K = d;
        go.Put(call); lack.Put(new Rect(call.x + 8, call.yMax + 3, call.width - 16, 27)); note.Put(new Rect(middle - 165 * d, cardY, 330 * d, cardH));
        purse.style.right = w - money.x; purse.style.top = money.y; purse.style.height = money.z;
        bunch.Lay(heads, cone, plate, one, d, (int)line, Feel.Hex(tall ? 0x9482cfu : 0xcba8e6u)); bunch.Plate.EnableInClassList("slim", squat); if (tall) bunch.PlaceInFront(niche); else bunch.PlaceBehind(pots[0].Leaves);

        stand = board + 12 * d; letters = (int)(d < 1 ? (cardW - 16) / 6.8f : (cardW - 24) / 9.3f); Break(); var pick = d < 1 ? new Vector2(104, 46) : new Vector2(136, 54);
        for (int i = 0; i < 3; i++)
        {
            var p = pots[i]; p.X = middle + (i - 1) * gap; float x = p.X - bucket.x / 2, y = stand - bucket.y, tip = board - size * 2.3f;
            p.Bucket.Put(new Rect(x, y, bucket.x, bucket.y), d); p.Leaves.Put(new Rect(x, y - 98 * d, bucket.x, 150 * d), d); p.Card.Put(new Rect(p.X - cardW / 2, cardY, cardW, cardH));
            p.Hit.Put(new Rect(p.X - gap / 2, tip, gap, cardY + cardH - tip)); p.Pick.Put(new Rect((gap - pick.x) / 2, y + bucket.y * .57f - pick.y / 2 - tip, pick.x, pick.y));
            if (p.Plant != null) p.Perk.Say(Even(Content.Flowers[p.Offer.Flower].Perk, letters));
        }
    }

    // ---- greeting ----------------------------------------------------------------------------------

    public override void Refresh()
    {
        var mabels = Game.Cart; bool open = mabels != null; mabel.Visible(open); bubble.Visible(open); foreach (var p in pots) p.Leaves.Visible(open);
        stage.Stop(); calm = stage.Calm = bunch.Calm = Board.App.Settings.Calm; stage.NoFlash = Board.App.Settings.NoFlash; bunch.Show(Game, true); time = 0; landing = .34f;
        if (open && mabels.Offers.Count > 0) Offer(); else Greet(!open ? "" : mabels.SoldOut ? soldOut : mabels.FreeVisit ? first : Any(mabels.CanVisit ? hello : dear));
    }

    void Greet(string line)
    {
        choosing = false; chosen = -1; bed.Plants.Clear(); foreach (var p in pots) { p.Plant = null; Clear(p); } if (line.Length > 0) Say(line); look = .36f;
        bool gone = Game.Cart == null, sold = !gone && Game.Cart.SoldOut; note.EnableInClassList("in", gone || sold);
        noteName.Say(gone ? "Back in five minutes" : "Sold out"); noteLine.Say(gone ? "Tortoise minutes." : "He has one of everything.");
    }

    static void Clear(Pot p) { p.Pick.RemoveFromClassList("in"); p.Card.RemoveFromClassList("in"); p.Card.RemoveFromClassList("on"); p.Flag.RemoveFromClassList("in"); p.Hit.Visible(false); p.Wait = 0; }

    /// <summary>What the visit costs, and what is still missing. He may earn it while he is standing here. The sign makes room for the play.</summary>
    void Price()
    {
        look = .2f; sign.EnableInClassList("up", stage.On); var mabels = Game.Cart; bool sale = mabels != null && !choosing && !stage.On && !mabels.SoldOut, lacks = sale && !mabels.CanVisit;
        go.EnableInClassList("in", sale); purse.EnableInClassList("in", sale); lack.EnableInClassList("in", lacks); if (!sale) return;
        has.Say(Num.Short(Game.S.Lettuce)); go.Frame(lacks ? "fr_grey" : "fr_yellow"); go.EnableInClassList("lacks", lacks); go.EnableInClassList("free", mabels.FreeVisit);
        goIcon.Visible(!mabels.FreeVisit); goPrice.Say(mabels.FreeVisit ? "First one's free" : Num.Short(mabels.Price)); if (!lacks) return;
        lackWords.Say(Num.Short(mabels.Price - Game.S.Lettuce) + " to go"); float part = Mathf.Clamp01((float)(Game.S.Lettuce / mabels.Price));
        if (Mathf.Abs(part - shown) > .004f) { shown = part; Ui.Fill(lackFill, part); }
    }

    void Visit()
    {
        if (choosing || stage.On || Game.Cart == null) return; double price = Game.Cart.Price;
        if (!Game.VisitCart()) { Sound.Play("nope", .6f); Ui.Pop(goPrice, 1, 1.4f); Say(Any(dear)); return; }
        if (price > 0) { Sound.Play("cash", .7f); Board.Glitter.Stream("ic_lettuce", Board.Glitter.From(purse), Board.Glitter.From(mabel), 6, 34 * zoom); }
        Board.App.Write(); Mood(1.4f); Offer();
    }

    // ---- choosing ----------------------------------------------------------------------------------

    /// <summary>Her three flowers come up out of their buckets.</summary>
    void Offer()
    {
        choosing = true; chosen = -1; time = 0; nudge = 3; note.RemoveFromClassList("in"); bed.Plants.Clear(); var offers = Game.Cart.Offers;
        for (int i = 0; i < 3; i++)
        {
            var p = pots[i]; Clear(p); p.Plant = null; if (i >= offers.Count) continue;
            p.Offer = offers[i]; var f = Content.Flowers[p.Offer.Flower]; int have = Game.Flower(p.Offer.Flower); p.Hit.Visible(true); p.Rise = new Spring(0); p.Wait = .18f + i * .16f;
            bed.Plants.Add(p.Plant = new FlowerPlant(p.Offer.Flower, p.Offer.Petals) { Size = size, Alpha = 0, Bucket = Room(f.Id) }); p.Name.Say(f.Name); p.Perk.Say(Even(f.Perk, letters));
            p.Have.Say(have == 2 ? "His is in full bloom" : "He has one"); p.Have.Visible(have > 0); p.Flag.EnableInClassList("in", have == 0);
        }
        Say(Any(choose)); Price(); Board.App.Hands.Open();
    }

    void Listen(VisualElement hit, int i)
    {
        hit.RegisterCallback<PointerEnterEvent>(e => { if (e.pointerType == Pointer.mouse) Choose(i); });
        hit.RegisterCallback<PointerLeaveEvent>(e => { if (e.pointerType == Pointer.mouse) Choose(-1); });
        hit.RegisterCallback<PointerDownEvent>(e => { if (pots[i].Plant != null) pots[i].Plant.Tall.V -= 2.4f; });
        hit.RegisterCallback<ClickEvent>(e => Tap(i, e.pointerType == Pointer.mouse));
        hit.userData = new Stop { At = hit, Bare = true, Tap = () => Pick(i), Look = on => Choose(on ? i : -1) };
    }

    public override VisualElement First => choosing ? pots[1].Hit : go;

    /// <summary>While a flower is being plucked, the button does what a finger does. The ring has nowhere to go then.</summary>
    public override bool Steer(Hands hands) { if (stage.On) stage.Steer(hands.Ok, hands.OkHeld); return stage.On; }

    /// <summary>A mouse has chosen by hovering. A finger chooses with the first tap and picks with the second.</summary>
    public void Tap(int i, bool mouse) { if (mouse || chosen == i) Pick(i); else Choose(i); }

    void Choose(int i)
    {
        if (!choosing || chosen == i) return; chosen = i;
        for (int j = 0; j < 3; j++) { var q = pots[j]; q.Pick.EnableInClassList("in", j == i); q.Card.EnableInClassList("on", j == i); q.Flag.EnableInClassList("in", j != i && q.Plant != null && Game.Flower(q.Offer.Flower) == 0); }
        if (i < 0 || pots[i].Plant == null) return; var p = pots[i]; p.Plant.Tall.V += 1.6f; p.Plant.Lean.V += Feel.Rnd(-60f, 60f);
        Ui.Pop(p.Bucket, .6f, Feel.Rnd(-.4f, .4f), 1.4f); Ui.Pop(p.Leaves, .5f); Sound.Play("petal_" + (1 + i * 2), .4f, 1, (i - 1) * .3f, .05f); Say(Content.Flowers[p.Offer.Flower].Line);
    }

    /// <summary>The choice counts at once. What follows is only theatre, so nothing is lost if the game is closed.</summary>
    public void Pick(int i)
    {
        var picked = pots[i].Plant; if (!choosing || time < .9f || picked == null) return; int before = Game.Flower(picked.Flower); var result = Game.PickFlower(i); if (result.Flower < 0) return;
        Board.App.Write(); choosing = false; chosen = -1; repeated = !result.New && !result.Better; stage.Begin(picked, result, before); bed.Plants.Remove(picked); pots[i].Plant = null; foreach (var p in pots) Clear(p);
        Ui.Pop(pots[i].Bucket, 1.1f, 0, 2); Sound.Play("pick_" + (1 + Feel.Rnd(4)), .7f); Say(Any(pluck)); bunch.Forget(); Price();
    }

    void Judged(bool yes) { Mood(yes ? 4 : 2.4f); Say(Any(yes ? loves : repeated ? again : lovesNot)); }

    /// <summary>The flower has reached the bouquet.</summary>
    void Planted(FlowerResult result) { bunch.Show(Game); bunch.Landed(result.Flower); Board.Street.Life.Gladden(); Greet(Game.Cart.SoldOut ? soldOut : Any(bye)); }

    // ---- Mabel --------------------------------------------------------------------------------------

    void Mood(float seconds) { smile = seconds; nod.V += 9; }
    void Say(string line) { said = line; Break(); Ui.Pop(bubble, .8f, Feel.Rnd(-.2f, .2f)); nod.V += 5; }
    /// <summary>Breaks her words into lines. They are shorter on phones while a flower stands right beside the bubble.</summary>
    void Break() => says.Say(Even(said, choosing ? speech : 28));

    /// <summary>One of several lines. What she has said goes to the end of the list, so she never repeats herself at once.</summary>
    static string Any(string[] lines)
    {
        int i = Feel.Rnd(lines.Length - 1); string line = lines[i]; for (; i < lines.Length - 1; i++) lines[i] = lines[i + 1];
        return lines[^1] = line;
    }

    /// <summary>Breaks a text into lines of about the same length, none longer than this, so that no word is left alone.</summary>
    public static string Even(string text, int most)
    {
        for (int lines = Mathf.CeilToInt(text.Length / (float)most); ; lines++)
        {
            var t = text.ToCharArray(); int from = 0, longest = 0;
            for (int i = 1; i <= lines; i++)
            {
                int end = i == lines ? t.Length : Space(text, from, t.Length * i / lines); if (end < 0) break;
                if (end < t.Length) t[end] = '\n'; longest = Mathf.Max(longest, end - from); from = end + 1;
            }
            if (longest <= most || lines > 4) return new string(t);
        }
    }

    /// <summary>The gap between two words that is nearest to this place, or -1. The end of a sentence is worth a detour of eight letters.</summary>
    static int Space(string text, int from, int near)
    {
        int best = -1, least = 99;
        for (int i = from + 1; i < text.Length; i++)
        {
            if (text[i] != ' ') continue; int far = Mathf.Abs(i - near) - (text[i - 1] is '.' or '?' ? 8 : 0); if (far < least) { least = far; best = i; }
        }
        return best;
    }

    // ---- every frame ----------------------------------------------------------------------------------

    public override void Step(float dt)
    {
        time += dt; if (!calm) drift += dt; cross.EnableInClassList("off", stage.Busy); if ((look -= dt) < 0) Price();
        if (landing > 0 && (landing -= dt) <= 0) Hop(); if (choosing && chosen < 0 && !calm && (nudge -= dt) < 0) Nudge();
        for (int i = 0; i < 3; i++) if (pots[i].Plant != null) Grow(pots[i], i, dt);
        Breathe(dt); Air(); bed.Step(dt); bunch.Step(dt); stage.Step(dt);
    }

    void Breathe(float dt)
    {
        smile -= dt; bool glad = smile > 0 || Game.Cart != null && Game.Cart.SoldOut; if (glad != smiling || time <= dt) { smiling = glad; idle.Visible(!glad); happy.Visible(glad); }
        float now = Time.unscaledTime, breath = Mathf.Sin(now * 1.5f); nod.To(0, 1.5f, .34f, dt);
        mabel.style.scale = new Scale(new Vector2(1 - breath * .004f, 1 + breath * .010f + nod.X * .012f)); mabel.style.rotate = new Rotate(Mathf.Sin(now * .7f) * .9f + nod.X * .5f);
    }

    /// <summary>A flower comes up, sways, and stretches when he looks at it.</summary>
    void Grow(Pot p, int i, float dt)
    {
        if (p.Wait > 0 && (p.Wait -= dt) <= 0) Sprout(p, i); if (p.Wait > 0) return;
        var f = p.Plant; float want = chosen == i ? 1.1f : chosen >= 0 ? .95f : 1; p.Rise.To(stage.On ? 0 : 1, 1.9f, stage.On ? 1 : .46f, dt);
        f.Size = Feel.Ease(f.Size, size * want, 12, dt); f.At = new Vector2(p.X, stand - (.12f + Seat(Content.Flowers[f.Flower].Id)) * size + (1 - p.Rise.X) * size * 2.6f);
        f.Lean.To(Mathf.Sin(Time.unscaledTime * 1.3f + i * 2) * 3.4f, 1.8f, .2f, dt); f.Tall.To(1, 2.8f, .26f, dt);
    }

    static void Sprout(Pot p, int i)
    {
        p.Plant.Alpha = 1; p.Plant.Tall.V = 4; p.Plant.Lean.V = Feel.Rnd(-120f, 120f); p.Card.AddToClassList("in");
        Sound.Play("pop_" + (i + 1), .5f, .9f + i * .12f, (i - 1) * .3f); Ui.Pop(p.Bucket, .9f, Feel.Rnd(-.5f, .5f)); Ui.Pop(p.Leaves, .7f);
    }

    /// <summary>Thick stems and wide leaves sit higher in the bucket.</summary>
    static float Seat(string flower) => flower switch { "cactus" => .08f, "cauliflower" => .14f, "broccoli" => .06f, "water_lily" => .20f, _ => 0 };
    /// <summary>The bucket has no room for the low leaves of the dandelion and the bluebell, the tag of the plastic flower and the pot of the cactus. These lines run close beside the stem.</summary>
    static Vector3? Room(string flower) => flower switch { "dandelion" => new(-.08f, .16f, .64f), "bluebell" => new(-9, .16f, .60f), "plastic" => new(-9, .14f, .585f), "cactus" => new(-.30f, .30f, .48f), _ => null };

    /// <summary>While he cannot decide, the flowers make themselves noticed, one after the other.</summary>
    void Nudge() { nudge = 1.2f; var plant = pots[nudged++ % 3].Plant; if (plant == null) return; plant.Tall.V += 1.5f; plant.Lean.V += Feel.Rnd(-50f, 50f); }

    /// <summary>The awning has come down, and everything on the counter feels it.</summary>
    void Hop() { if (!choosing) foreach (var p in pots) { Ui.Pop(p.Bucket, .5f, Feel.Rnd(-.3f, .3f), 1.5f); Ui.Pop(p.Leaves, .5f, 0, 1.5f); } bunch.Hop(); }

    /// <summary>Clouds drift by and the lamps breathe. Nothing is drawn again for it.</summary>
    void Air()
    {
        float way = wind.x + wind.y; cloud.style.translate = new Translate(Mathf.Repeat(drift * 5 + way * .30f, way), 0); snail.style.translate = new Translate(Mathf.Repeat(drift * 3 + way * .56f, way), 0);
        for (int i = 0; i < 3; i++) shine[i].style.opacity = calm ? .7f : .65f + .35f * Mathf.Sin(Time.unscaledTime * 1.6f + i * 2.1f);
    }

    public override void Closed() { Board.Resized -= Lay; stage.Stop(); }
}
