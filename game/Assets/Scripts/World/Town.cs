using System;
using System.Collections.Generic;
using UnityEngine;

namespace Traffic;

/// <summary>Sky, backdrop, the far pavement with its shops, and the flat ground of every lane.</summary>
public sealed class Town
{
    public const float Pitch = 1.56f, LaneHeight = 1.36f, Kerb = .20f, DoorStep = .44f;

    sealed class Thing
    {
        public Art Art; public string Season; public float X, Back; public bool Flip; public int Id;
        public Spring Y = new(0); public float Wait;
    }

    readonly List<Thing> things = new(), hers = new();
    readonly Tile[] lanes = new Tile[6], season = new Tile[4];
    readonly Tile kerb, grass, far, paving, skyline, skylineLit, hills, wavesA, wavesB, twinkles, lights, lightsLit;
    readonly Art crossing, cafe, table, sun, moon, star;
    readonly Art[] clouds;
    readonly Part[] cross = new Part[6];
    readonly (float x, float y, float s, float v, int art)[] sky;
    float lastTop = -1, time;

    /// <summary>0 to 1: how far each lane is rolled out.</summary>
    public readonly float[] Open = { 1, 0, 0, 0, 0, 0 };
    public Season Season;
    public float CafeBounce;
    /// <summary>The ending draws the table itself.</summary>
    public bool HideTable;
    /// <summary>0 to 1: strings of lamps along the far pavement.</summary>
    public float Lamps;

    // ---- her side of the street, behind the café. Only the ending rolls it out. ----
    public const float Yard = 2.2f, HerPavement = 2.5f;
    /// <summary>0 to 1 each: the yard behind the café, her lanes counted from the café outwards (hers are the other way round), and her pavement.</summary>
    public float YardOut, HerOut; public readonly float[] Hers = new float[6];
    /// <summary>Paints what stands on her lanes: the kind of lane and its height. Lane 6 is her pavement.</summary>
    public Action<Ink, int, float> OnHers;
    public float HersY(int i) { float y = things[0].Y.X + Yard * YardOut; for (int k = 0; k < i && k < 6; k++) y += Pitch * Mathf.Max(0, Hers[k]); return y; }
    float Lift => YardOut <= 0 ? 0 : HersY(6) - things[0].Y.X + HerPavement * HerOut - .62f * Mathf.Clamp01(YardOut);

    public float Y(int lane) { float y = 0; for (int i = 0; i < lane && i < 6; i++) y += Pitch * Mathf.Max(0, Open[i]); return y; }
    public float TopY => Y(6);
    /// <summary>Height at which the café's doorstep is drawn right now.</summary>
    public float CafeY => things[0].Y.X + DoorStep;
    public float CafeX => 0;

    public Town()
    {
        string[] names = { "bike", "road", "rail", "water", "runway", "stars" };
        for (int i = 0; i < 6; i++) lanes[i] = Atlas.Strip("lane_" + names[i]);
        kerb = Atlas.Strip("kerb"); grass = Atlas.Strip("kerb_grass"); far = Atlas.Strip("pavement_far"); paving = Atlas.Strip("paving");
        skyline = Atlas.Strip("skyline"); skylineLit = Atlas.Strip("skyline_lit"); hills = Atlas.Strip("hills"); wavesA = Atlas.Strip("lane_water_a"); wavesB = Atlas.Strip("lane_water_b"); twinkles = Atlas.Strip("lane_stars_a");
        lights = Atlas.Strip("string_lights"); lightsLit = Atlas.Strip("string_lights_lit");
        crossing = Atlas.Get("crossing"); cafe = Atlas.Get("cafe"); table = Atlas.Get("cafe_table"); sun = Atlas.Get("sun"); moon = Atlas.Get("moon"); star = Atlas.Get("fx_spark");
        clouds = new[] { Atlas.Get("cloud_a"), Atlas.Get("cloud_b"), Atlas.Get("cloud_c") };
        for (int i = 0; i < 6; i++) cross[i] = crossing[i == 3 ? "planks" : i == 5 ? "glow" : "main"];
        sky = new (float, float, float, float, int)[9];
        for (int i = 0; i < sky.Length; i++) sky[i] = (Feel.Hash(i * 7) * 40 - 20, .30f + .62f * Feel.Hash(i * 7 + 1), .75f + .6f * Feel.Hash(i * 7 + 2), .05f + .10f * Feel.Hash(i * 7 + 3), i % 3);
        Build();
    }

    // Everything on the far side, laid out from the café outwards.
    void Build()
    {
        void Add(string art, float x, float back, bool flip = false, string season = null)
        {
            var t = new Thing { Art = season == null ? Atlas.Get(art) : null, Season = season, X = x, Back = back, Flip = flip, Id = things.Count }; things.Add(t);
        }
        float Row(string[] row, float x, int side, float gap)
        {
            foreach (var n in row)
            {
                if (n == "") { x += side * .9f; continue; }
                var a = Atlas.Get(n); if (a.Missing) continue;
                float w = a.Length; Add(n, x + side * (side > 0 ? -a.MinX : a.MaxX), DoorStep); x += side * (w + gap);
            }
            return x;
        }
        Add("cafe", 0, DoorStep);
        Row(new[] { "bookshop", "house_tall", "bakery", "snail_mail", "house_round", "cinema", "clock_shop", "laundrette" }, -3.75f, -1, .10f);
        Row(new[] { "laundrette", "house_round", "clock_shop", "cinema", "house_tall", "bookshop", "bakery", "snail_mail" }, 4.35f, 1, .10f);
        // Behind the gap next to the café
        Add(null, -3.05f, .50f, false, "tree_round"); Add(null, 3.95f, .62f, true, "tree_tall");
        // In front, along the kerb
        Add("lamp_post", -2.62f, .20f); Add("lamp_post", 4.35f, .20f, true); Add("cafe_table", 2.98f, .22f);
        Add("planter", -1.85f, .30f); Add("bollard", -3.55f, .16f); Add("bench", -4.9f, .22f); Add("parking_meter", -6.3f, .18f); Add("hydrant", -7.0f, .18f); Add("mailbox", -8.1f, .20f);
        Add(null, -9.3f, .20f, false, "bush"); Add("lamp_post", -10.2f, .20f); Add("bus_stop", -14.1f, .22f); Add("bin", -12.2f, .18f); Add(null, -16.2f, .22f, true, "tree_round"); Add("bench", -17f, .22f); Add("lamp_post", -18.6f, .20f);
        Add("street_sign", 5.25f, .18f); Add(null, 6.3f, .20f, true, "bush"); Add("hydrant", 7.2f, .18f); Add("parking_meter", 8.3f, .18f, true); Add("bin", 9.2f, .18f); Add("lamp_post", 10.4f, .20f, true); Add("bench", 12f, .22f, true);
        for (int i = 0; i < 2; i++) { int s = i == 0 ? -1 : 1; Add(null, s * 23.5f, .20f, i == 0, "bush"); Add("bench", s * 25.5f, .22f, i == 1); Add("lamp_post", s * 28, .20f, i == 1); }
        Add("planter", 13.8f, .22f); Add(null, 15.4f, .22f, false, "tree_round"); Add("mailbox", 17f, .20f, true); Add("lamp_post", 20.9f, .20f, true);
    }

    /// <summary>The houses across the street from the café, seen only at the end. Hers is the round one.</summary>
    void BuildHers()
    {
        float x = -3.1f; foreach (var n in new[] { "house_round", "house_tall", "clock_shop", "bookshop", "house_round", "bakery", "house_tall", "laundrette", "snail_mail" }) { var a = Atlas.Get(n); hers.Add(new Thing { Art = a, X = x - a.MaxX, Id = hers.Count }); x -= a.Length + .12f; }
        x = 3.0f; foreach (var n in new[] { "house_tall", "bakery", "house_round", "snail_mail", "house_tall", "laundrette", "house_round", "cinema", "bookshop" }) { var a = Atlas.Get(n); hers.Add(new Thing { Art = a, X = x - a.MinX, Id = hers.Count }); x += a.Length + .12f; }
    }

    void DrawHerSide(Ink ink, in Daylight.Mood m)
    {
        float top = things[0].Y.X, kerbY = HersY(6), out1 = Mathf.Max(0, HerOut);
        if (hers.Count == 0) BuildHers();
        ink.Strip(paving, kerbY, Paint.White, 0, out1, HerPavement / 4);
        foreach (var t in hers)
        {
            if (t.X + t.Art.MaxX * 1.2f < ink.Left || t.X + t.Art.MinX * 1.2f > ink.Right) continue;
            float k = Mathf.Max(0, out1 * 1.6f - Mathf.Min(.6f, Mathf.Abs(t.X) * .03f)); k = Mathf.Min(k, 1 + (out1 - 1) * .6f); if (k <= .02f) continue;
            Drawing.Whole(ink, t.Art, Pose.At(t.X, kerbY + (HerPavement - .25f) * out1, 1, k), new Look { Tint = Paint.White, Night = m.Night, Wheel = -time * 12 });
        }
        OnHers?.Invoke(ink, 6, kerbY);
        for (int i = 5; i >= 0; i--)
        {
            float q = Mathf.Max(0, Hers[i]), y = HersY(i); int kind = 5 - i; if (q <= .001f) continue;
            ink.Strip(lanes[kind], y, Paint.White, 3, q);
            if (kind == 3) { ink.Strip(wavesB, y, Paint.White, 1.3f - time * .10f % 8, q); ink.Strip(wavesA, y, Paint.White, time * .17f % 8, q); }
            if (kind == 5) ink.Strip(twinkles, y, Feel.Fade(Paint.White, .72f), -time * .05f % 8, q, 1, Fx.Lit);
            var p = cross[kind]; if (p != null) ink.Draw(p, Pose.At(p.At.x, y + p.At.y * q, 1, q), Paint.White, kind == 5 ? Fx.Lit : Fx.None);
            ink.Strip(i % 2 == 0 ? grass : kerb, y + LaneHeight * q, Paint.White, 0, q);
            if (q > .6f) OnHers?.Invoke(ink, kind, y);
        }
        ink.Strip(paving, top, Paint.White, 2, Mathf.Max(0, YardOut), Yard / 4);
    }

    public void Step(float dt)
    {
        time += dt;
        float top = TopY; bool snap = lastTop < 0 || dt > .5f;
        foreach (var t in things)
        {
            // Each building follows the moving kerb a moment after its neighbour, which makes the street hop in a wave.
            if (snap) { t.Y = new Spring(top); continue; }
            t.Y.To(top, 2.1f - Mathf.Min(.9f, Mathf.Abs(t.X) * .055f), .46f, dt);
        }
        lastTop = top;
        CafeBounce = Feel.Ease(CafeBounce, 0, 6, dt);
        for (int i = 0; i < sky.Length; i++) { ref var c = ref sky[i]; c.x += c.v * dt; if (c.x > 24) c.x = -24; }
    }

    public void DrawBack(Ink ink, View view, in Daylight.Mood m)
    {
        ink.On(Layer.Back);
        float top = things[0].Y.X, lift = Lift, horizon = top + .60f + lift, h = Mathf.Max(1, view.Top - horizon), x0 = view.Left, w = view.Right - view.Left;
        // Sky in three stops
        Color32 a = m.SkyTop, b = m.SkyMid, c = m.SkyLow;
        ink.Box(x0, horizon + h * .46f, w, h * .54f + .1f, a, b, Fx.Lit);
        ink.Box(x0, horizon - .3f, w, h * .46f + .3f, b, c, Fx.Lit);

        if (m.Stars > .02f)
            for (int i = 0; i < 70; i++)
            {
                float sx = x0 + Feel.Hash(i * 3) * w, sy = horizon + (.22f + .78f * Feel.Hash(i * 3 + 1)) * h, tw = .55f + .45f * MathF.Sin(time * (1 + Feel.Hash(i) * 2.2f) + i * 2.1f), s = .018f + .04f * Feel.Hash(i * 3 + 2) * Feel.Hash(i * 5);
                var col = i % 5 == 0 ? Paint.Butter : i % 7 == 0 ? Paint.Sky : Paint.White;
                float size = s * view.Size;
                if (i % 9 == 0) ink.Draw(star.Parts.Length > 0 ? star.Parts[0] : Atlas.Disc, Pose.At(sx, sy, size * 4.5f * (.7f + .3f * tw)), Feel.Fade(col, m.Stars * tw), Fx.Lit);
                else ink.Draw(Atlas.Disc, Pose.At(sx, sy, size), Feel.Fade(col, m.Stars * tw), Fx.Lit);
            }
        if (m.Aurora > .02f) Aurora(ink, x0, w, horizon, h, m.Aurora);

        float ux = view.Tall ? .30f : .24f;       // keep sun and moon beside the café
        float fx = Mathf.Lerp(view.FreeLeft, view.FreeRight, .5f), half = (view.FreeRight - view.FreeLeft) / 2;
        if (m.SunY > -.25f)
        {
            float sx = fx + half * (m.SunX < .05f ? 0 : .62f + ux * .2f), sy = horizon + h * Mathf.Min(.86f, m.SunY), r = .62f * view.Size;
            ink.Light(sx, sy, r * 5.5f, Feel.Hex(0xffe9a8), .42f);
            ink.Light(sx, sy, r * 2.6f, Feel.Hex(0xfff3cf), .5f);
            var p = Pose.At(sx, sy, r / .62f * .8f); var look = Look.Plain(); look.Fx = Fx.Lit; look.Wheel = time * 5;
            Drawing.Whole(ink, sun, p, look);
        }
        if (m.Moon > .02f)
        {
            float mx = fx - half * .66f, my = horizon + h * .78f + (1 - m.Moon) * -h * .5f; var look = Look.Plain(1); look.Fx = Fx.Lit; look.Tint = Feel.Fade(Paint.White, m.Moon);
            ink.Light(mx, my, 2.6f * view.Size, Feel.Hex(0xcfd8ff), .34f * m.Moon);
            Drawing.Whole(ink, moon, Pose.At(mx, my, view.Size * .85f), look);
        }
        foreach (var (cx, cy, s, _, n) in sky)
        {
            var art = clouds[n]; var tint = (Color32)m.Cloud; tint.a = (byte)(Mathf.Lerp(235, 130, m.Night));
            float y = horizon + h * Mathf.Min(.95f, cy) + MathF.Sin(time * .3f + cx) * .04f, span = w * .5f + 2.5f, x = (view.Left + view.Right) / 2 + cx / 22f * Mathf.Max(span, 9);
            foreach (var part in art.Parts) ink.Draw(part, Pose.At(x, y, s * Mathf.Lerp(1, view.Size, .6f)).Move(part.At.x, part.At.y), tint, Fx.Lit);
        }
        ink.Strip(hills, top + .52f + lift, m.Hills, 1.7f, 1.45f, 1.3f, Fx.Lit);
        ink.Strip(skyline, top + .50f + lift, m.City, .4f, 1, 1.15f, Fx.Lit);
        if (m.Night > .05f) ink.Strip(skylineLit, top + .50f + lift, Feel.Hex(0xffd98a, (byte)(m.Night * 190)), .4f, 1, 1.15f, Fx.Lit);
        // haze where the city meets the ground
        Color32 haze = m.SkyLow; haze.a = 0; Color32 thick = m.SkyLow; thick.a = 120;
        ink.Box(x0, horizon - .1f, w, 1.5f, haze, thick, Fx.Lit);

        if (lift > 0) DrawHerSide(ink, m);
        ink.Strip(far, top - .02f, Paint.White);
        foreach (var t in things) if (t.Back >= .40f) DrawThing(ink, t, m.Night);
        if (Lamps > .01f)
        {
            float y = top + 2.75f + (1 - Feel.BackOut(Lamps)) * 1.5f; ink.Strip(lights, y, Feel.Fade(Paint.White, Lamps), 1.1f); ink.Strip(lightsLit, y, Feel.Fade(Paint.White, Lamps * (.55f + .30f * m.Night)), 1.1f, 1, 1, Fx.Lit);
        }
        foreach (var t in things) if (t.Back < .40f) DrawThing(ink, t, m.Night);
    }

    void DrawThing(Ink ink, Thing t, float night)
    {
        var art = t.Art ?? Atlas.Get($"{t.Season}_{Names[(int)Season]}");
        if (HideTable && art == table) return;
        float y = t.Y.X + t.Back, stretch = Mathf.Clamp(t.Y.V * .022f, -.10f, .16f);
        if (t.X + art.MaxX * 1.3f < ink.Left || t.X - art.MaxX * 1.3f > ink.Right) return;
        if (art == cafe) stretch += CafeBounce * .05f;
        if (t.Back < .4f && !art.Missing) ink.Shadow(t.X, y + .01f, art.Length * .46f, .06f, .18f);
        var look = Look.Plain(night); look.Fx = Fx.None; look.Bob = MathF.Sin(time * 1.1f + t.X) * (t.Season != null ? .28f : .1f);
        look.Wheel = art.Name == "clock_shop" ? -time * 12 : -time * 210;      // the hand of the clock, the drum of the laundrette
        Drawing.Whole(ink, art, Pose.At(t.X, y, (t.Flip ? -1 : 1) * (1 - stretch * .5f), 1 + stretch), look);
    }

    static readonly string[] Names = { "spring", "summer", "autumn", "winter" };

    void Aurora(Ink ink, float x0, float w, float horizon, float h, float strength)
    {
        Color32 g = Feel.Hex(0x5cf0b0), v = Feel.Hex(0xa06bff); const int n = 28;
        for (int band = 0; band < 2; band++)
            for (int i = 0; i < n; i++)
            {
                float u = (i + .5f) / n, x = x0 + w * i / n, s = time * (.10f + band * .05f);
                float y = horizon + h * (.48f + band * .17f + .10f * MathF.Sin(u * 5 + s * 3 + band * 2) + .04f * MathF.Sin(u * 13 - s * 5)), high = h * (.26f + .10f * MathF.Sin(u * 8 + s * 4 + band));
                float k = strength * (.16f + .14f * MathF.Sin(u * 9 + s * 6) + .07f * MathF.Sin(u * 31 + s * 9)); if (k <= 0) continue;
                var low = Color32.Lerp(g, v, .5f + .5f * MathF.Sin(u * 4 + band * 2)); low.a = (byte)(255 * Mathf.Clamp01(k)); var up = v; up.a = 0;
                var down = low; down.a = 0;
                ink.Box(x, y, w / n + .01f, high, up, low, Fx.Lit | Fx.Add); ink.Box(x, y - high * .22f, w / n + .01f, high * .22f, low, down, Fx.Lit | Fx.Add);
            }
    }

    public void DrawGround(Ink ink, View view, in Daylight.Mood m)
    {
        ink.On(Layer.Back);
        // Near pavement, in slabs that keep their size on the screen
        float s = view.Size * 1.06f;
        ink.Strip(paving, -4f * s, Paint.White, 0, 1, s);
        if (view.Bottom < -4f * s) ink.Box(view.Left, view.Bottom, view.Right - view.Left, -4f * s - view.Bottom + .02f, Feel.Hex(0xd3c8bd));
        for (int i = 0; i < 6; i++)
        {
            float k = Open[i], y = Y(i);
            if (k <= .001f) continue;
            float q = Mathf.Max(0, k);
            ink.Strip(lanes[i], y, Paint.White, 0, q);
            if (i == 3) { ink.Strip(wavesB, y + MathF.Sin(time * .9f) * .02f, Paint.White, 1.3f - time * .10f % 8, q); ink.Strip(wavesA, y + MathF.Sin(time * 1.3f + 1) * .025f, Paint.White, time * .17f % 8, q); }
            if (i == 5) ink.Strip(twinkles, y, Feel.Fade(Paint.White, .72f + .28f * MathF.Sin(time * 1.7f)), -time * .05f % 8, q, 1, Fx.Lit);
            if (i == 4 && m.Night > .1f) Beacons(ink, view, y, q, m.Night);
            var p = cross[i]; if (p != null) ink.Draw(p, Pose.At(p.At.x, y + p.At.y * q, 1, q), Paint.White, i == 5 ? Fx.Lit : Fx.None);
            ink.Strip(i % 2 == 0 ? grass : kerb, y + LaneHeight * q, Paint.White, 0, q);
        }
    }

    void Beacons(Ink ink, View view, float y, float open, float night)
    {
        for (float x = Mathf.Floor(view.Left) + .5f; x < view.Right; x += 1)
        {
            int i = Mathf.RoundToInt(x - .5f); float chase = Mathf.Repeat(time * 1.6f - i * .12f, 1), k = night * (.30f + .5f * Mathf.Max(0, 1 - chase * 3));
            var c = (i & 1) == 0 ? Paint.Sky : Paint.Butter;
            ink.Light(x, y + .055f * open, .34f, c, k); ink.Light(x, y + (LaneHeight - .055f) * open, .34f, c, k);
        }
    }
}
