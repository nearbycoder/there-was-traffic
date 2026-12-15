using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;

namespace Traffic;

public enum Spin : byte { None, Wheel, Lid, Prop, Bob }

/// <summary>One picture in the atlas. Left and Top lead from its pivot to its upper left corner.</summary>
public class Sprite2
{
    public byte Page;
    public float U0, V0, U1, V1, Left, Top, W, H;
}

public sealed class Part : Sprite2
{
    public string Name;
    public Vector2 At;
    public Vector2[] Also = Array.Empty<Vector2>();
    public Spin Spin;
    public bool Lit, Text, Hue;
}

public struct Spot { public float X, Y, Scale; }
public struct Glow { public float X, Y, R, Power; public Color32 Color; public bool Beam; }

/// <summary>A drawing made of parts, in painting order.</summary>
public sealed class Art
{
    public string Name;
    public bool Poses, Missing;
    public Part[] Parts = Array.Empty<Part>();
    public Glow[] Glows = Array.Empty<Glow>();
    public float MinX, MaxX, MinY, MaxY;
    internal readonly Dictionary<string, Spot> Spots = new();

    public Part this[string part] { get { foreach (var p in Parts) if (p.Name == part) return p; return null; } }
    public Spot At(string anchor, float x = 0, float y = 0) => Spots.TryGetValue(anchor, out var s) ? s : new Spot { X = x, Y = y, Scale = 1 };
    public bool Has(string anchor) => Spots.ContainsKey(anchor);
    public float Length => MaxX - MinX;
    public float Height => MaxY;
}

public sealed class Tile : Sprite2 { public string Name; }
public sealed class Glyph : Sprite2 { public float Advance; }

/// <summary>All drawings of the game. See art/pack.py for the file format.</summary>
public static class Atlas
{
    static readonly Dictionary<string, Art> arts = new();
    static readonly Dictionary<string, Tile> tiles = new();
    static readonly Dictionary<string, Sprite> icons = new();
    static readonly Glyph[] glyphs = new Glyph[128];
    static readonly Glyph times = new();

    public static Texture2D[] Pages { get; private set; } = Array.Empty<Texture2D>();
    public static Sprite2 White, Glow, Beam, Shadow, Soft, Disc;

    // The editor keeps statics between play sessions: start every session with fresh pages.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() { foreach (var t in Pages) if (t) UnityEngine.Object.DestroyImmediate(t); Pages = Array.Empty<Texture2D>(); }

    public static void Load()
    {
        if (Pages.Length > 0 && Pages[0]) return;
        arts.Clear(); tiles.Clear(); icons.Clear(); Array.Clear(glyphs, 0, glyphs.Length);
        var lines = Resources.Load<TextAsset>("Art/atlas").text.Split('\n');
        Texture2D[] ui = null;
        Art art = null; var parts = new List<Part>(); var glows = new List<Glow>(); float size = 2048;

        void Close()
        {
            if (art == null) return;
            art.Parts = parts.ToArray(); art.Glows = glows.ToArray(); parts.Clear(); glows.Clear();
            art.MinX = art.MinY = 1e9f; art.MaxX = art.MaxY = -1e9f;
            foreach (var p in art.Parts) if (!p.Lit)
            {
                Grow(art, p, p.At);
                foreach (var a in p.Also) Grow(art, p, a);
            }
            arts[art.Name] = art; art = null;
        }

        foreach (var line in lines)
        {
            if (line.Length < 3) continue;
            var f = line.Split(' ');
            switch (f[0])
            {
                case "pages": size = F(f[3]); Pages = Read("atlas", int.Parse(f[1]), (int)size); ui = Read("ui", int.Parse(f[2]), (int)size); break;
                case "art": Close(); art = new Art { Name = f[1], Poses = f[2] == "1" }; break;
                case "part":
                {
                    var p = new Part { Name = f[1] }; Rect(p, f, 2, size); Box(p, f, 7);
                    p.At = new Vector2(F(f[11]), F(f[12]));
                    p.Spin = f[13] switch { "wheel" => Spin.Wheel, "lid" => Spin.Lid, "prop" => Spin.Prop, "bob" => Spin.Bob, _ => Spin.None };
                    p.Lit = f[14].Contains('l'); p.Text = f[14].Contains('t'); p.Hue = f[14].Contains('h');
                    int n = int.Parse(f[15]);
                    if (n > 0) { p.Also = new Vector2[n]; for (int i = 0; i < n; i++) p.Also[i] = new Vector2(F(f[16 + i * 2]), F(f[17 + i * 2])); }
                    parts.Add(p); break;
                }
                case "anchor": art.Spots[f[1]] = new Spot { X = F(f[2]), Y = F(f[3]), Scale = F(f[4]) }; break;
                case "glow":
                    ColorUtility.TryParseHtmlString("#" + f[4], out var c);
                    glows.Add(new Glow { X = F(f[1]), Y = F(f[2]), R = F(f[3]), Color = c, Power = F(f[5]), Beam = f[6].StartsWith("beam") }); break;
                case "tile": Close(); { var t = new Tile { Name = f[1] }; Rect(t, f, 2, size); t.W = F(f[7]); t.H = F(f[8]); t.Top = t.H; tiles[f[1]] = t; } break;
                case "glyph":
                    Close(); int code = int.Parse(f[1]); var g = code < 128 ? glyphs[code] = new Glyph() : times;
                    Rect(g, f, 2, size); Box(g, f, 7); g.Advance = F(f[11]); break;
                case "icon":
                    // Frames are drawn at three pixels for one interface unit, and their edges do not stretch.
                    var edges = f.Length > 12 ? new Vector4(F(f[9]), F(f[10]), F(f[11]), F(f[12])) : Vector4.zero;
                    icons[f[1]] = Sprite.Create(ui[int.Parse(f[2])], new Rect(F(f[3]), F(f[4]), F(f[5]), F(f[6])), new Vector2(.5f, .5f), f[1].StartsWith("fr_") ? 300 : F(f[5]) / F(f[7]), 0, SpriteMeshType.FullRect, edges); break;
            }
        }
        Close();
        White = Get("_white").Parts[0]; Glow = Get("_glow").Parts[0]; Beam = Get("_beam").Parts[0]; Shadow = Get("_shadow").Parts[0]; Soft = Get("_soft").Parts[0]; Disc = Get("_disc").Parts[0];
        // The white square is stretched a lot: stay well inside it.
        (float du, float dv) = ((White.U1 - White.U0) * .4f, (White.V1 - White.V0) * .4f);
        White.U0 += du; White.U1 -= du; White.V0 += dv; White.V1 -= dv;
    }

    /// <summary>A drawing by name. A missing one gives an empty drawing, never null.</summary>
    public static Art Get(string name)
    {
        if (arts.TryGetValue(name, out var a)) return a;
        Debug.LogWarning($"No drawing called '{name}'");
        return arts[name] = new Art { Name = name, Missing = true };
    }

    /// <summary>The first of these drawings that exists.</summary>
    public static Art Get(string name, string otherwise) => arts.TryGetValue(name, out var a) && !a.Missing ? a : Get(otherwise);

    public static Tile Strip(string name) => tiles.TryGetValue(name, out var t) ? t : null;
    public static Glyph Letter(char c) => c == '×' ? times : c < 128 ? glyphs[c] : null;

    /// <summary>A picture for the interface.</summary>
    public static Sprite Icon(string name)
    {
        if (icons.TryGetValue(name, out var s)) return s;
        Debug.LogWarning($"No interface picture called '{name}'");
        return icons[name] = null;
    }

    static Texture2D[] Read(string stem, int count, int size)
    {
        // One buffer for all pages: a browser can only clear up managed leftovers when the frame is over, and its memory never shrinks again.
        var pages = new Texture2D[count]; using var buffer = new NativeArray<byte>(size * size, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
        for (int i = 0; i < count; i++)
        {
            var file = Resources.Load<TextAsset>($"Art/{stem}_{i}");
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = $"{stem}_{i}", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave };
            if (stem == "ui") t.anisoLevel = 8;   // frames are squeezed in one direction only and must stay crisp in the other
            Unpack(file.GetData<byte>().AsReadOnlySpan(), buffer.AsSpan(), t.GetPixelData<Color32>(0).AsSpan(), size); t.Apply(true, true);
            pages[i] = t; Resources.UnloadAsset(file);
        }
        return pages;
    }

    // A page is a list of drawings, each with its own palette of up to 256 colours, followed by all their pixels, packed with LZ4.
    static void Unpack(ReadOnlySpan<byte> file, Span<byte> pixels, Span<Color32> page, int size)
    {
        page.Clear(); int count = BinaryPrimitives.ReadInt32LittleEndian(file), bytes = BinaryPrimitives.ReadInt32LittleEndian(file[4..]);
        var rects = MemoryMarshal.Cast<byte, ushort>(file.Slice(8, count * 10)); int colours = 0; for (int i = 0; i < count; i++) colours += rects[i * 5 + 4];
        var palettes = MemoryMarshal.Cast<byte, Color32>(file.Slice(8 + count * 10, colours * 4)); Lz4(file[(8 + count * 10 + colours * 4)..], pixels[..bytes]);
        for (int i = 0, at = 0, first = 0; i < count; i++)
        {
            int x = rects[i * 5], y = rects[i * 5 + 1], w = rects[i * 5 + 2], h = rects[i * 5 + 3], n = rects[i * 5 + 4]; var palette = palettes.Slice(first, n); first += n;
            for (int row = h - 1; row >= 0; row--, at += w)
            {
                var from = pixels.Slice(at, w); var to = page.Slice((y + row) * size + x, w);
                for (int c = 0; c < to.Length; c++) to[c] = palette[from[c]];
            }
        }
    }

    static void Lz4(ReadOnlySpan<byte> from, Span<byte> to)
    {
        int i = 0, o = 0;
        while (true)
        {
            int token = from[i++], n = token >> 4; if (n == 15) n += More(from, ref i);
            from.Slice(i, n).CopyTo(to[o..]); i += n; o += n;
            if (i >= from.Length) return;
            int back = from[i] | from[i + 1] << 8; i += 2; n = token & 15; if (n == 15) n += More(from, ref i); n += 4;
            if (back >= n) to.Slice(o - back, n).CopyTo(to[o..]); else if (back == 1) to.Slice(o, n).Fill(to[o - 1]); else for (int k = 0; k < n; k++) to[o + k] = to[o + k - back];
            o += n;
        }
    }
    static int More(ReadOnlySpan<byte> from, ref int i) { int n = 0; byte b; do { b = from[i++]; n += b; } while (b == 255); return n; }

    static void Grow(Art a, Part p, Vector2 at)
    {
        a.MinX = Mathf.Min(a.MinX, at.x + p.Left); a.MaxX = Mathf.Max(a.MaxX, at.x + p.Left + p.W);
        a.MaxY = Mathf.Max(a.MaxY, at.y + p.Top); a.MinY = Mathf.Min(a.MinY, at.y + p.Top - p.H);
    }

    static void Rect(Sprite2 s, string[] f, int i, float size)
    {
        s.Page = byte.Parse(f[i]); float x = F(f[i + 1]), y = F(f[i + 2]), w = F(f[i + 3]), h = F(f[i + 4]);
        s.U0 = x / size; s.V0 = y / size; s.U1 = (x + w) / size; s.V1 = (y + h) / size;
    }

    static void Box(Sprite2 s, string[] f, int i) { s.Left = F(f[i]); s.Top = F(f[i + 1]); s.W = F(f[i + 2]); s.H = F(f[i + 3]); }
    static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
}
