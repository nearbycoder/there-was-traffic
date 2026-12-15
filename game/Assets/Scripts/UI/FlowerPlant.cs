using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>
/// One flower, put together from its parts, so that it can bend, hop and lose its petals one by one.
/// Inside, measures are those of the drawing: the stem ends at (0,0) and y goes up.
/// </summary>
public sealed class FlowerPlant
{
    /// <summary>A flower in full bloom is drawn this much larger.</summary>
    public const float Full = 1.42f;
    const int Joints = 7;
    static readonly Color32 light = Paint.White, dim = Feel.Hex(0xe9e2f6);

    /// <summary>Place in Content.Flowers.</summary>
    public readonly int Flower;
    public readonly int Petals;
    /// <summary>How much of every petal is there: 0 plucked, 1 grown.</summary>
    public readonly float[] Grown;
    /// <summary>Where the stem ends, in units of the bed.</summary>
    public Vector2 At;
    /// <summary>Units of the bed for one unit of the drawing.</summary>
    public float Size = 100;
    /// <summary>Degrees, clockwise.</summary>
    public float Turn;
    public float Alpha = 1;
    /// <summary>How far the head hangs over, in degrees.</summary>
    public Spring Lean;
    /// <summary>1 is the usual height, less is squashed.</summary>
    public Spring Tall = new(1);
    /// <summary>Size of the petals and the centre, without the stem.</summary>
    public Spring Head = new(1);
    /// <summary>Shows the one picture of the flower in full bloom instead of the parts.</summary>
    public bool Bloomed;
    /// <summary>Only a cut-out of the flower in full bloom, in the colour of Paper.</summary>
    public bool Missing { get => missing; set { missing = value; if (value && !cutout.Page) cutout = FlowerCutout.Of(Flower); } }
    public Color32 Paper = Paint.White;
    /// <summary>Soft light behind the flower, 0 to 1.</summary>
    public float Glow;
    /// <summary>It stands in a bucket: below z nothing is drawn to the left of x and to the right of y, because it would stick out beside the bucket.</summary>
    public Vector3? Bucket;
    /// <summary>A long stem leads from here to where the drawn one ends.</summary>
    public Vector2? Foot;

    readonly FlowerPiece stem, petal, centre, bloom, cane; readonly Vector2 neck; FlowerPiece cutout; bool missing;

    public FlowerPlant(int flower, int petals)
    {
        Flower = flower; Petals = petals; Grown = new float[petals]; for (int i = 0; i < petals; i++) Grown[i] = 1;
        string id = Content.Flowers[flower].Id; var art = Atlas.Get(id); var h = art.At("head", 0, 1.6f); neck = new Vector2(h.X, h.Y); FlowerPiece Piece(string part) => new(id + "." + part, art[part]);
        stem = Piece("stem"); petal = Piece("petal"); centre = Piece("centre"); bloom = new FlowerPiece(id + "_bloom", Atlas.Get(id + "_bloom")["main"]); cane = new FlowerPiece("daisy.stem", Atlas.Get("daisy")["stem"]);
    }

    /// <summary>Petals that are still on.</summary>
    public int Left { get { int n = 0; foreach (float g in Grown) if (g > .5f) n++; return n; } }

    /// <summary>Middle of the head, in units of the bed.</summary>
    public Vector2 Middle => Bloomed || Missing ? Place(new Vector2(0, bloom.H * .66f)) : Place(Bent(neck, out _));

    /// <summary>Stands the flower so that the middle of its head is here.</summary>
    public void Hang(Vector2 head) => At += head - Middle;

    /// <summary>Takes the last petal off and gives it away. The head jerks after it.</summary>
    public FlowerPetal Pluck()
    {
        int i = Left - 1; float angle = Angle(i); Bent(neck, out float hang); float turn = angle + hang + Turn * Mathf.Deg2Rad, scale = Size * Head.X; var at = Middle; Grown[i] = 0;
        Lean.V += Mathf.Sin(angle) * 150; Tall.V += Mathf.Cos(angle) * .9f; Head.V -= 1.6f;
        return new FlowerPetal(petal, at, turn, scale);
    }

    /// <summary>The petals come back, one after the other.</summary>
    public void Mend(float step)
    {
        for (int i = 0; i < Petals; i++)
        {
            if (Grown[i] >= 1) continue; if (step < 1 && i > 0 && Grown[i - 1] < .35f) return; if (step < 1 && Grown[i] == 0) Sound.Play("pop_" + (1 + i % 3), .16f, 1.2f + i * .05f, 0, .05f);
            Grown[i] = Mathf.Min(1, Grown[i] + step);
        }
    }

    float Angle(int i) => i * Mathf.PI * 2 / Petals;

    // ---- geometry -------------------------------------------------------------------------------

    /// <summary>The stem bends like a fishing rod. Gives the new place of a point of the drawing and, in radians, how far it has turned.</summary>
    Vector2 Bent(Vector2 p, out float turn)
    {
        turn = Mathf.Max(0, p.y) / neck.y * Lean.X * Mathf.Deg2Rad; float s = Mathf.Sin(turn), c = Mathf.Cos(turn);
        var spine = Mathf.Abs(turn) < .001f ? new Vector2(0, p.y) : new Vector2(p.y / turn * (1 - c), p.y / turn * s);
        return spine + new Vector2(c * p.x, -s * p.x);
    }

    /// <summary>From the drawing to the bed.</summary>
    Vector2 Place(Vector2 p)
    {
        float h = Tall.X, w = 1 + (1 - h) * .7f, x = p.x * w * Size, y = -p.y * h * Size, a = Turn * Mathf.Deg2Rad, s = Mathf.Sin(a), c = Mathf.Cos(a);
        return new Vector2(At.x + x * c - y * s, At.y + x * s + y * c);
    }

    // ---- drawing --------------------------------------------------------------------------------

    public void Draw(MeshGenerationContext c)
    {
        if (Size <= 0 || Alpha <= .004f) return;
        if (Missing) { Strip(c, cutout, bloom.H - bloom.Top, Paper); return; }
        if (Glow > 0) FlowerPiece.Halo(c, Middle, Size * (Bloomed ? .95f : 1.1f), Feel.Fade(Feel.Hex(0xfff0a8), Glow * Alpha));
        if (Bloomed) { if (Foot != null) Cane(c); Strip(c, bloom, bloom.H - bloom.Top, light); return; }
        if (Bucket is { } b) { Strip(c, stem.Cut(-9, 9, b.z, 9), 0, light); Strip(c, stem.Cut(b.x, b.y, -9, b.z), 0, light); } else Strip(c, stem, 0, light);
        if (Foot != null) Cane(c); int n = 0; foreach (float g in Grown) if (g > .01f) n++;
        var middle = Bent(neck, out float hang); if (n > 0 && petal.Page)
        {
            var m = c.Allocate(n * 4, n * 6, petal.Page); ushort v = 0;
            for (int i = 0; i < Petals; i++) if (Grown[i] > .01f) { Turned(m, petal, middle, hang + Angle(i), Head.X * Grown[i], Feel.Fade(i % 2 == 0 ? light : dim, Alpha)); FlowerPiece.Face(m, ref v); }
        }
        if (centre.Page) { var m = c.Allocate(4, 6, centre.Page); ushort v = 0; Turned(m, centre, middle, hang, Head.X, Feel.Fade(light, Alpha)); FlowerPiece.Face(m, ref v); }
    }

    /// <summary>The long stem swings from the end of the drawn one down to the foot. It is a slice of a drawn stem, repeated.</summary>
    void Cane(MeshGenerationContext c)
    {
        if (!cane.Page) return; var m = c.Allocate(Joints * 2 + 2, Joints * 6, cane.Page); var tint = Feel.Fade(light, Alpha);
        float U(float x) => Mathf.Lerp(cane.Uv.xMin, cane.Uv.xMax, (x - cane.Left) / cane.W); float v = Mathf.Lerp(cane.Uv.yMax, cane.Uv.yMin, (cane.Top - .07f) / cane.H), l = U(-.15f), r = U(.15f);
        Vector2 a = Place(new Vector2(.02f, .08f)), d = Foot.Value, way = (a - Place(new Vector2(.02f, .4f))).normalized; float far = (d - a).magnitude;
        Vector2 b = a + way * (far * .45f), e = d + new Vector2((a.x - d.x) * .10f, -far * .40f);
        for (int i = 0; i <= Joints; i++)
        {
            float t = i / (float)Joints, u = 1 - t; var p = u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * e + t * t * t * d; var along = u * u * (b - a) + 2 * u * t * (e - b) + t * t * (d - e);
            var side = new Vector2(-along.y, along.x).normalized * (Size * .15f); FlowerPiece.Corner(m, p + side, l, v, tint); FlowerPiece.Corner(m, p - side, r, v, tint);
        }
        Ribbon(m);
    }

    /// <summary>Joins a row of corner pairs, left and right, into one band.</summary>
    static void Ribbon(MeshWriteData m) { for (int i = 0; i < Joints; i++) { int a = i * 2; FlowerPiece.Three(m, a, a + 1, a + 3); FlowerPiece.Three(m, a, a + 3, a + 2); } }

    /// <summary>A picture that bends with the stem.</summary>
    void Strip(MeshGenerationContext c, in FlowerPiece p, float lift, Color32 tint)
    {
        if (!p.Page) return; var m = c.Allocate(Joints * 2 + 2, Joints * 6, p.Page); tint = Feel.Fade(tint, Alpha);
        for (int i = 0; i <= Joints; i++)
        {
            float t = i / (float)Joints, y = p.Top - p.H * t + lift, v = Mathf.Lerp(p.Uv.yMax, p.Uv.yMin, t);
            FlowerPiece.Corner(m, Place(Bent(new Vector2(p.Left, y), out _)), p.Uv.xMin, v, tint); FlowerPiece.Corner(m, Place(Bent(new Vector2(p.Left + p.W, y), out _)), p.Uv.xMax, v, tint);
        }
        Ribbon(m);
    }

    /// <summary>A picture that turns around its pivot, which sits at a point of the drawing.</summary>
    void Turned(MeshWriteData m, in FlowerPiece p, Vector2 pivot, float angle, float scale, Color32 tint)
    {
        float s = Mathf.Sin(angle) * scale, c = Mathf.Cos(angle) * scale; Vector2 At(float x, float y) => Place(pivot + new Vector2(x * c + y * s, y * c - x * s));
        FlowerPiece.Corner(m, At(p.Left, p.Top), p.Uv.xMin, p.Uv.yMax, tint); FlowerPiece.Corner(m, At(p.Left + p.W, p.Top), p.Uv.xMax, p.Uv.yMax, tint);
        FlowerPiece.Corner(m, At(p.Left + p.W, p.Top - p.H), p.Uv.xMax, p.Uv.yMin, tint); FlowerPiece.Corner(m, At(p.Left, p.Top - p.H), p.Uv.xMin, p.Uv.yMin, tint);
    }
}

/// <summary>A picture from the interface pages together with its place around its pivot.</summary>
public readonly struct FlowerPiece
{
    public readonly Texture2D Page; public readonly Rect Uv; public readonly float Left, Top, W, H;

    public FlowerPiece(string icon, Part part)
    {
        var s = Atlas.Icon(icon); Page = s && part != null ? s.texture : null; Uv = default; Left = Top = W = H = 0; if (!Page) return;
        Uv = new Rect(s.rect.x / Page.width, s.rect.y / Page.height, s.rect.width / Page.width, s.rect.height / Page.height); Left = part.Left; Top = part.Top; W = part.W; H = part.H;
    }

    public FlowerPiece(Texture2D page, Rect uv, float left, float top, float w, float h) { Page = page; Uv = uv; Left = left; Top = top; W = w; H = h; }

    /// <summary>The part of the picture between these lines, which count from its pivot.</summary>
    public FlowerPiece Cut(float left, float right, float low, float high)
    {
        left = Mathf.Max(left, Left); right = Mathf.Min(right, Left + W); low = Mathf.Max(low, Top - H); high = Mathf.Min(high, Top); float u = Uv.width / W, v = Uv.height / H;
        return new FlowerPiece(Page, new Rect(Uv.x + (left - Left) * u, Uv.yMax - (Top - low) * v, (right - left) * u, (high - low) * v), left, high, right - left, high - low);
    }

    public static void Corner(MeshWriteData m, Vector2 at, float u, float v, Color32 tint) => m.SetNextVertex(new Vertex { position = new Vector3(at.x, at.y, Vertex.nearZ), tint = tint, uv = new Vector2(u, v) });

    public static void Three(MeshWriteData m, int a, int b, int c) { m.SetNextIndex((ushort)a); m.SetNextIndex((ushort)b); m.SetNextIndex((ushort)c); }
    /// <summary>Joins the next four corners, given clockwise.</summary>
    public static void Face(MeshWriteData m, ref ushort from) { Three(m, from, from + 1, from + 2); Three(m, from, from + 2, from + 3); from += 4; }

    /// <summary>A round soft light without a picture.</summary>
    public static void Halo(MeshGenerationContext c, Vector2 at, float radius, Color32 color)
    {
        const int n = 20; if (color.a < 2) return; var m = c.Allocate(1 + n * 2, n * 9); var half = color; half.a = (byte)(color.a * .42f); var none = color; none.a = 0; Corner(m, at, 0, 0, color);
        for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius; Corner(m, at + d * .5f, 0, 0, half); Corner(m, at + d, 0, 0, none); }
        for (int i = 0; i < n; i++) { int a = 1 + i * 2, b = 1 + (i + 1) % n * 2; Three(m, 0, a, b); Three(m, a, a + 1, b + 1); Three(m, a, b + 1, b); }
    }
}

/// <summary>
/// The flowers he is still missing, as if cut out of paper: one flat colour, a light edge and faint lines. They are made once, from the
/// pictures in full bloom, because a tint can only darken a picture and see-through ones would pile up into a mess.
/// </summary>
static class FlowerCutout
{
    const int Wide = 140, High = 192, Across = 7, Margin = 2, Rim = 9; static Texture2D page;

    public static FlowerPiece Of(int flower)
    {
        if (!page) page = Make(); float w = page.width, h = page.height; var at = Place(flower); var part = Atlas.Get(Content.Flowers[flower].Id + "_bloom")["main"];
        return new FlowerPiece(page, new Rect(at.x / w, at.y / h, at.width / w, at.height / h), part.Left, part.Top, part.W, part.H);
    }

    /// <summary>Pixels of the page that belong to one flower.</summary>
    static RectInt Place(int flower) => new(flower % Across * Wide + Margin, flower / Across * High + Margin, Wide - 2 * Margin, High - 2 * Margin);

    static Texture2D Make()
    {
        int n = Content.Flowers.Length, w = Wide * Across, h = High * ((n + Across - 1) / Across); var before = RenderTexture.active;
        var all = new Texture2D(w, h, TextureFormat.RGBA32, false) { hideFlags = HideFlags.DontSave, wrapMode = TextureWrapMode.Clamp }; all.SetPixels32(new Color32[w * h]);
        for (int i = 0; i < n; i++)
        {
            var s = Atlas.Icon(Content.Flowers[i].Id + "_bloom"); if (!s) continue; var size = new Vector2(s.texture.width, s.texture.height); var at = Place(i);
            var one = RenderTexture.GetTemporary(at.width, at.height, 0, RenderTextureFormat.ARGB32); Graphics.Blit(s.texture, one, s.rect.size / size, s.rect.position / size);
            RenderTexture.active = one; all.ReadPixels(new Rect(0, 0, at.width, at.height), at.x, at.y, false); RenderTexture.ReleaseTemporary(one);
        }
        RenderTexture.active = before;

        // How far is it to the outside? One sweep from each side, counted in half steps.
        var c = all.GetPixels32(); var far = new byte[c.Length]; for (int i = 0; i < c.Length; i++) far[i] = c[i].a < 128 ? (byte)0 : (byte)99;
        void Near(int i, int j, int step) { if (far[j] + step < far[i]) far[i] = (byte)(far[j] + step); }
        for (int i = w + 1; i < c.Length; i++) if (far[i] > 0) { Near(i, i - 1, 2); Near(i, i - w, 2); Near(i, i - w - 1, 3); Near(i, i - w + 1, 3); }
        for (int i = c.Length - w - 2; i >= 0; i--) if (far[i] > 0) { Near(i, i + 1, 2); Near(i, i + w, 2); Near(i, i + w + 1, 3); Near(i, i + w - 1, 3); }
        for (int i = 0; i < c.Length; i++)
        {
            float shade = .80f + .20f * (c[i].r * 3 + c[i].g * 6 + c[i].b) / 2550f, rim = Mathf.Clamp01((Rim - far[i]) / 2f);
            Color32 made = Color.Lerp(new Color(.70f * shade, .60f * shade, .79f * shade), Color.white, rim); made.a = c[i].a; c[i] = made;
        }
        all.SetPixels32(c); all.Apply(false, true); return all;
    }
}

/// <summary>A petal on its way to the ground.</summary>
public struct FlowerPetal
{
    readonly FlowerPiece piece; Vector2 at, speed; float turn, age; readonly float size, phase, life;

    public FlowerPetal(in FlowerPiece piece, Vector2 pivot, float angle, float size)
    {
        this.piece = piece; this.size = size; turn = angle; age = 0; phase = Feel.Rnd(0, 6.28f); life = Feel.Rnd(1.5f, 2.1f);
        var out_ = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)); at = pivot + out_ * (piece.Top - piece.H / 2) * size; speed = out_ * size * Feel.Rnd(4.6f, 6f) + new Vector2(Feel.Rnd(-.4f, .4f), -.9f) * size;
    }

    /// <summary>Pulled away fast, then rocking down like paper. False when it is gone.</summary>
    public bool Step(float dt)
    {
        age += dt; speed *= Mathf.Exp(-4.4f * dt); speed.y += 5.4f * size * dt; at += speed * dt; float swing = Mathf.Clamp01(age * 2.2f);
        at.x += Mathf.Cos(age * 5.2f + phase) * size * .62f * swing * dt; turn += (Mathf.Sin(age * 5.2f + phase) * 3.4f * swing + (1 - swing) * 5) * dt; return age < life;
    }

    /// <summary>A gust from this point sweeps it away.</summary>
    public void Blow(Vector2 from, float push) { speed += (at - from).normalized * push; age = Mathf.Max(age, life - .6f); }

    public readonly void Draw(MeshGenerationContext c)
    {
        if (!piece.Page) return; var m = c.Allocate(4, 6, piece.Page); ushort v = 0; var tint = Feel.Fade(Paint.White, (life - age) * 2.5f); var uv = piece.Uv; var p = at;
        float s = Mathf.Sin(turn), k = Mathf.Cos(turn), w = piece.W * size / 2 * (.35f + .65f * Mathf.Abs(Mathf.Cos(age * 2.6f))), h = piece.H * size / 2;
        Vector2 At(float x, float y) => new(p.x + x * k - y * s, p.y + x * s + y * k);
        FlowerPiece.Corner(m, At(-w, -h), uv.xMin, uv.yMax, tint); FlowerPiece.Corner(m, At(w, -h), uv.xMax, uv.yMax, tint);
        FlowerPiece.Corner(m, At(w, h), uv.xMax, uv.yMin, tint); FlowerPiece.Corner(m, At(-w, h), uv.xMin, uv.yMin, tint); FlowerPiece.Face(m, ref v);
    }
}

/// <summary>A layer with flowers in it, and the petals that have come off.</summary>
public sealed class FlowerBed : VisualElement
{
    public readonly List<FlowerPlant> Plants = new(); readonly List<FlowerPetal> loose = new(16); bool painted;

    public FlowerBed() { pickingMode = PickingMode.Ignore; style.position = Position.Absolute; style.left = style.top = style.right = style.bottom = 0; generateVisualContent += Draw; }

    public void Drop(FlowerPetal petal) => loose.Add(petal);
    public void Blow(Vector2 from, float push) { for (int i = 0; i < loose.Count; i++) { var p = loose[i]; p.Blow(from, push); loose[i] = p; } }

    public void Step(float dt)
    {
        for (int i = loose.Count - 1; i >= 0; i--) { var p = loose[i]; if (p.Step(dt)) loose[i] = p; else loose.RemoveAt(i); }
        if (Plants.Count + loose.Count > 0 || painted) MarkDirtyRepaint();
    }

    void Draw(MeshGenerationContext c) { painted = Plants.Count + loose.Count > 0; foreach (var p in Plants) p.Draw(c); foreach (var p in loose) p.Draw(c); }
}
