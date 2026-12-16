using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Traffic;

/// <summary>What is painted over what. Within a layer, later calls paint over earlier ones.</summary>
public enum Layer { Back, Traffic, Loot, Front, Air, Words, Top, Count }

/// <summary>Lit: the time of day does not matter. Soft: it matters less, for things the player has to see at night. Add: light. Boil: wobbling lines.</summary>
[Flags] public enum Fx { None = 0, Lit = 1, Add = 2, Boil = 4, Soft = 8 }

/// <summary>Collects every sprite of the frame and draws them all as one mesh.</summary>
public sealed class Ink
{
    [StructLayout(LayoutKind.Sequential)]
    struct Vertex { public float X, Y, Z; public Color32 Tint; public float U, V; public byte Page, Flash, Flags, Hue; }

    sealed class Sheet { public Vertex[] V = new Vertex[2048]; public int N; }

    const int MaxQuads = 16383;
    static readonly VertexAttributeDescriptor[] Format =
    {
        new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
        new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
        new(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
        new(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm8, 4),
    };
    static readonly int DayFarId = Shader.PropertyToID("_DayFar"), DayNearId = Shader.PropertyToID("_DayNear"), ViewYId = Shader.PropertyToID("_ViewY"), BoilId = Shader.PropertyToID("_Boil");

    readonly Sheet[] sheets = new Sheet[(int)Layer.Count];
    readonly Mesh mesh;
    Sheet sheet;

    public Material Material { get; }
    public int Quads { get; private set; }
    public float BoilSize = 1f;
    /// <summary>Less than 1 for people who cannot stand bright flashes.</summary>
    public float FlashSize = 1f;
    /// <summary>Sprites outside this rectangle are skipped.</summary>
    public float Left = -1e9f, Right = 1e9f, Bottom = -1e9f, Top = 1e9f;

    public Ink()
    {
        for (int i = 0; i < sheets.Length; i++) sheets[i] = new Sheet();
        sheet = sheets[0];
        mesh = new Mesh { name = "Street", hideFlags = HideFlags.DontSave };
        mesh.MarkDynamic();
        mesh.SetVertexBufferParams(MaxQuads * 4, Format);
        mesh.SetIndexBufferParams(MaxQuads * 6, IndexFormat.UInt16);
        var ix = new ushort[MaxQuads * 6];
        for (int q = 0, i = 0; q < MaxQuads; q++) { int b = q * 4; ix[i++] = (ushort)b; ix[i++] = (ushort)(b + 1); ix[i++] = (ushort)(b + 2); ix[i++] = (ushort)b; ix[i++] = (ushort)(b + 2); ix[i++] = (ushort)(b + 3); }
        mesh.SetIndexBufferData(ix, 0, 0, ix.Length);
        mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);

        Material = new Material(Resources.Load<Shader>("Shaders/Ink")) { hideFlags = HideFlags.DontSave };
        for (int i = 0; i < 14; i++) Material.SetTexture("_P" + i, Atlas.Pages[Mathf.Min(i, Atlas.Pages.Length - 1)]);

        var go = new GameObject("Street");
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = Material; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    public void On(Layer layer) => sheet = sheets[(int)layer];

    /// <summary>Draws one picture. The tint is an ordinary colour with alpha.</summary>
    public void Draw(Sprite2 s, in Pose p, Color32 tint, Fx fx = Fx.None, float flash = 0, float hue = 0) => Draw(s, p, tint, tint, fx, flash, hue);

    /// <summary>Draws one picture with one tint along its top and another along its bottom.</summary>
    public void Draw(Sprite2 s, in Pose p, Color32 top, Color32 bottom, Fx fx = Fx.None, float flash = 0, float hue = 0)
    {
        if (s == null || (top.a == 0 && bottom.a == 0)) return;
        float x0 = s.Left, x1 = x0 + s.W, y1 = s.Top, y0 = y1 - s.H;
        float ax = p.X + p.Ax * x0 + p.Bx * y0, ay = p.Y + p.Ay * x0 + p.By * y0, bx = p.X + p.Ax * x0 + p.Bx * y1, by = p.Y + p.Ay * x0 + p.By * y1;
        float cx = p.X + p.Ax * x1 + p.Bx * y1, cy = p.Y + p.Ay * x1 + p.By * y1, dx = p.X + p.Ax * x1 + p.Bx * y0, dy = p.Y + p.Ay * x1 + p.By * y0;
        if ((ax < Left && bx < Left && cx < Left && dx < Left) || (ax > Right && bx > Right && cx > Right && dx > Right)
            || (ay < Bottom && by < Bottom && cy < Bottom && dy < Bottom) || (ay > Top && by > Top && cy > Top && dy > Top)) return;
        Put(s.Page, ax, ay, bx, by, cx, cy, dx, dy, s.U0, s.V0, s.U1, s.V1, bottom, top, fx, flash, hue);
    }

    void Put(byte page, float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy, float u0, float v0, float u1, float v1, Color32 low, Color32 high, Fx fx, float flash, float hue)
    {
        var t = sheet; int n = t.N;
        if (n + 4 > t.V.Length) Array.Resize(ref t.V, t.V.Length * 2);
        byte fl = (byte)(Mathf.Clamp01(flash * FlashSize) * 255), h = (byte)(Mathf.Repeat(hue, 1) * 255);
        ref var a = ref t.V[n]; a.X = ax; a.Y = ay; a.Z = 0; a.Tint = low; a.U = u0; a.V = v0; a.Page = page; a.Flash = fl; a.Flags = (byte)fx; a.Hue = h;
        ref var b = ref t.V[n + 1]; b.X = bx; b.Y = by; b.Z = 0; b.Tint = high; b.U = u0; b.V = v1; b.Page = page; b.Flash = fl; b.Flags = (byte)fx; b.Hue = h;
        ref var c = ref t.V[n + 2]; c.X = cx; c.Y = cy; c.Z = 0; c.Tint = high; c.U = u1; c.V = v1; c.Page = page; c.Flash = fl; c.Flags = (byte)fx; c.Hue = h;
        ref var d = ref t.V[n + 3]; d.X = dx; d.Y = dy; d.Z = 0; d.Tint = low; d.U = u1; d.V = v0; d.Page = page; d.Flash = fl; d.Flags = (byte)fx; d.Hue = h;
        t.N = n + 4;
    }

    /// <summary>A plain coloured box, from its lower left corner.</summary>
    public void Box(float x, float y, float w, float h, Color32 top, Color32 bottom, Fx fx = Fx.None)
    {
        var s = Atlas.White;
        if (w <= 0 || h <= 0 || x > Right || x + w < Left || y > Top || y + h < Bottom) return;
        Put(s.Page, x, y, x, y + h, x + w, y + h, x + w, y, s.U0, s.V0, s.U1, s.V1, bottom, top, fx, 0, 0);
    }

    public void Box(float x, float y, float w, float h, Color32 color, Fx fx = Fx.None) => Box(x, y, w, h, color, color, fx);

    /// <summary>Any four corners, in order around the shape, in one colour.</summary>
    public void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color, Fx fx = Fx.None)
    {
        var s = Atlas.White; Put(s.Page, a.x, a.y, b.x, b.y, c.x, c.y, d.x, d.y, s.U0, s.V0, s.U1, s.V1, color, color, fx, 0, 0);
    }

    /// <summary>Soft round light, added to what is below.</summary>
    public void Light(float x, float y, float r, Color32 color, float strength)
    {
        if (strength <= .004f) return;
        color.a = (byte)(Mathf.Clamp01(strength) * 255);
        Draw(Atlas.Glow, Pose.At(x, y, r), color, Fx.Lit | Fx.Add);
    }

    public void Shadow(float x, float y, float rx, float ry, float alpha = .24f)
    {
        Draw(Atlas.Shadow, Pose.At(x, y, rx, ry / .3f), new Color32(43, 22, 52, (byte)(Mathf.Clamp01(alpha) * 255)));
    }

    /// <summary>Fills the whole width with a ground strip. Height may be squeezed while a lane rolls out.</summary>
    public void Strip(Tile t, float y, Color32 tint, float offset = 0, float stretch = 1, float scale = 1, Fx fx = Fx.None)
    {
        if (t == null || stretch <= 0) return;
        float w = t.W * scale, x = Mathf.Floor((Left - offset) / w) * w + offset;
        for (; x < Right; x += w) Draw(t, Pose.At(x, y, scale, scale * stretch), tint, fx);
    }

    /// <summary>How wide a text is in the inked digits, at size 1.</summary>
    public static float Wide(ReadOnlySpan<char> text) { float w = 0; foreach (char c in text) w += Atlas.Letter(c)?.Advance ?? .3f; return w; }

    /// <summary>Writes a short number or word with the inked digits. Returns its width.</summary>
    public float Write(ReadOnlySpan<char> text, float x, float y, float size, Color32 color, float align = .5f, float turn = 0, Fx fx = Fx.Lit)
    {
        float w = Wide(text);
        var p = Pose.At(x, y, size).Turn(turn).Move(-w * align, 0);
        foreach (char c in text) { var g = Atlas.Letter(c); if (g == null) { p = p.Move(.3f, 0); continue; } Draw(g, p, color, fx); p = p.Move(g.Advance, 0); }
        return w * size;
    }

    public void Begin() { foreach (var s in sheets) s.N = 0; Quads = 0; sheet = sheets[0]; }

    public void End(Color dayFar, Color dayNear, float time)
    {
        int at = 0;
        foreach (var s in sheets)
        {
            int n = Mathf.Min(s.N, MaxQuads * 4 - at);
            if (n <= 0) continue;
            mesh.SetVertexBufferData(s.V, 0, at, n, 0, MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers);
            at += n;
        }
        Quads = at / 4;
        mesh.SetSubMesh(0, new SubMeshDescriptor(0, Quads * 6) { bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f), vertexCount = at }, MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds);
        Material.SetColor(DayFarId, dayFar); Material.SetColor(DayNearId, dayNear);
        Material.SetVector(ViewYId, new Vector4(Bottom, 1f / Mathf.Max(.01f, Top - Bottom)));
        Material.SetVector(BoilId, new Vector4(.00042f * BoilSize, Mathf.Floor(time * 6.5f) % 64));
    }
}
