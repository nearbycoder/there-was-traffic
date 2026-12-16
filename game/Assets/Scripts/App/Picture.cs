using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Traffic;

/// <summary>The window and the picture in it: full screen, resolution, how many pictures a second, and how sharp they are. What can be chosen depends on the device.</summary>
public static class Picture
{
    /// <summary>A computer, a browser (maybe on a phone), or a phone or tablet.</summary>
    public static bool Web => Application.platform == RuntimePlatform.WebGLPlayer;
    public static bool Desktop => !Application.isMobilePlatform && !Web;
    /// <summary>Phones show everything full screen anyway, except for web pages. There the browser decides: the one on an iPhone never allows it.</summary>
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern int TrafficCanFill();
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void TrafficStay();
    public static bool CanFill => TrafficCanFill() > 0;
#else
    public static bool CanFill => !Application.isMobilePlatform;
    static void TrafficStay() { }
#endif
#if UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern void TrafficShow();
#else
    static void TrafficShow() { }
#endif

    static readonly Vector2Int[] usual =
    {
        new(960, 540), new(1024, 768), new(1280, 720), new(1280, 800), new(1366, 768), new(1440, 900), new(1600, 900), new(1920, 1080), new(1920, 1200),
        new(2560, 1080), new(2560, 1440), new(2560, 1600), new(3440, 1440), new(3840, 2160), new(5120, 1440), new(5120, 2880)
    };
    const int Unset = int.MinValue;
    static int rate = Unset, frames, hertz, wide, shown; static float sharp = 1, settle, hoping, again; static Settings wish; static bool renewed, ours, filled;

    public static Vector2Int Now => new(Screen.width, Screen.height);
    /// <summary>All points of the display the window is on.</summary>
    public static Vector2Int Display { get { var d = Screen.mainWindowDisplayInfo; return d.width > 0 ? new(d.width, d.height) : new(Screen.currentResolution.width, Screen.currentResolution.height); } }
    /// <summary>The same from one side to the other, for those who want to know in every frame.</summary>
    public static int Wide => wide > 0 ? wide : wide = Display.x;
    public static int Hertz => Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value);

    // ---- resolution -----------------------------------------------------------------------------

    /// <summary>The resolutions to choose from, small to large: for a window the usual ones that fit into the room there is, for full screen parts of the whole display.</summary>
    public static List<Vector2Int> Sizes(bool full, Vector2Int room, Vector2Int now)
    {
        var all = new List<Vector2Int> { now }; void Add(Vector2Int s) { if (!all.Contains(s)) all.Add(s); }
        if (full) { Add(room); foreach (float part in new[] { 5 / 6f, 3 / 4f, 2 / 3f, 1 / 2f, 1 / 3f }) { var s = new Vector2Int(Mathf.RoundToInt(room.x * part / 2) * 2, Mathf.RoundToInt(room.y * part / 2) * 2); if (Mathf.Min(s.x, s.y) >= 600) Add(s); } }
        else foreach (var s in usual) if (s.x <= room.x && s.y <= room.y && s.x >= room.x * .3f) Add(s);
        all.Sort((a, b) => a.x * a.y != b.x * b.y ? (a.x * a.y).CompareTo(b.x * b.y) : a.x.CompareTo(b.x)); return all;
    }

    public static List<Vector2Int> Sizes() => Sizes(Screen.fullScreen, Screen.fullScreen ? Display : Free.size, Now);

    /// <summary>The one of them that comes nearest to a part of the whole display.</summary>
    public static Vector2Int Part(Vector2Int display, float part) { var best = display; foreach (var s in Sizes(true, display, display)) if (Mathf.Abs(s.x - display.x * part) < Mathf.Abs(best.x - display.x * part)) best = s; return best; }

    public static void Resize(Vector2Int size, Settings set) { if (Screen.fullScreen) set.Part = (float)size.x / Display.x; else { set.Window = size; settle = .4f; } Screen.SetResolution(size.x, size.y, Screen.fullScreenMode); }

    /// <summary>Full screen, or back to the window as it was.</summary>
    public static void Fill(bool on, Settings set)
    {
        if (!Desktop) { Screen.fullScreen = on; hoping = on ? 1.5f : 0; return; }
        if (on) { if (!Screen.fullScreen) set.Window = Now; var s = Part(Display, set.Part); Screen.SetResolution(s.x, s.y, FullScreenMode.FullScreenWindow); return; }
        var w = set.Window; var free = Free; if (w.x < 320 || w.y < 240 || w.x > free.width || w.y > free.height) w = Suiting(free.size); Screen.SetResolution(w.x, w.y, FullScreenMode.Windowed); settle = 1;
    }

    // ---- the window on the display ------------------------------------------------------------------

    /// <summary>What a window can cover: the display without the bars of the system, less the window's own. All of this is counted in pixels, on Retina displays, too.</summary>
    static RectInt Free { get { var f = Screen.mainWindowDisplayInfo.workArea; if (f.width < 320 || f.height < 240) f = new RectInt(Vector2Int.zero, Display); f.height -= Mathf.CeilToInt(f.height * .03f); return f; } }

    /// <summary>A window that suits the room there is.</summary>
    public static Vector2Int Suiting(Vector2Int free) { float w = Mathf.Min(free.x * .8f, free.y * .88f * 16 / 9); return new(Mathf.RoundToInt(w / 2) * 2, Mathf.RoundToInt(w * 9 / 32) * 2); }

    /// <summary>Into the middle, if a part of it is outside.</summary>
    static void Show()
    {
        if (!Desktop || Screen.fullScreen) return; var f = Free; Vector2Int at = Screen.mainWindowPosition, size = Now; if (at.x >= f.x && at.y >= f.y && at.x + size.x <= f.xMax && at.y + size.y <= f.yMax) return;
        Screen.MoveMainWindowTo(Screen.mainWindowDisplayInfo, new Vector2Int(f.x + Mathf.Max(0, (f.width - size.x) / 2), f.y + Mathf.Max(0, (f.height - size.y) / 2)));
    }

    /// <summary>
    /// Unity opens the same window everywhere at the first start: tiny on a Retina display, too wide for a small one. Later it remembers the last one, but the display may be another.
    /// Whoever starts the game with a size of their own gets that.
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSplashScreen)]
    static async void First()
    {
        ours = Desktop && !Application.isEditor && !Application.isBatchMode && System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-screen-width") < 0; if (!ours || Screen.fullScreen) return;
        const string known = "traffic.window"; var f = Free; var now = Now; bool fits = now.x <= f.width * 1.02f && now.y <= f.height * 1.04f; if (PlayerPrefs.GetInt(known, 0) > 0 && fits) return;
        PlayerPrefs.SetInt(known, 1); var s = Suiting(f.size); Screen.SetResolution(s.x, s.y, FullScreenMode.Windowed); for (int i = 0; i < 4; i++) await Awaitable.NextFrameAsync(); Show();
    }

    /// <summary>
    /// Some Macs take the whole display instead of the part that has been chosen: at the start, and when a window becomes full screen. It may also be another display
    /// than last time. So the size is looked at once more after every such change.
    /// </summary>
    static void Watch()
    {
        bool full = Screen.fullScreenMode == FullScreenMode.FullScreenWindow; if (full != filled || Wide != shown) { filled = full; shown = Wide; again = !full ? 0 : frames < 9 ? .01f : 1.5f; }
        if (again > 0 && (again -= Time.unscaledDeltaTime) <= 0 && Part(Display, wish.Part) is var s && s != Now) Screen.SetResolution(s.x, s.y, FullScreenMode.FullScreenWindow);
    }

    // ---- how many, and how sharp ------------------------------------------------------------------

    /// <summary>
    /// As many as a phone draws by itself: 60, or whatever comes nearest to that. Android shows every picture for a whole number of beats of the display, so
    /// that asking one with 90 of them for 60 pictures would get 45.
    /// </summary>
    public static int Even(int hertz) => hertz < 60 ? 60 : hertz / (hertz / 60);

    /// <summary>Pictures per second to choose from. 0 is as many as the screen shows, -1 as many as the machine can do.</summary>
    public static List<int> Rates()
    {
        var all = new List<int>(); int most = Hertz; if (Web) return new() { 30, 0 };
        if (!Desktop) { all.AddRange(new[] { 30, 0 }); if (most > 75 && most != Even(most) && Application.platform != RuntimePlatform.IPhonePlayer) all.Add(most); return all; }
        all.Add(30); if (most > 75) all.Add(60); if (most > 130) all.Add(120); all.Add(0); all.Add(-1); return all;
    }

    public static string Name(int rate) => rate == -1 ? "No limit" : rate > 0 ? rate + " a second" : Application.isMobilePlatform && !Web ? Even(Hertz) + " a second" : "Automatic";

    public static void Apply(Settings set) { wish = set; renewed = true; }

    /// <summary>
    /// Called in every frame. An iPhone only has its clock for pictures once the first of them have been drawn: asked for a frame rate before that, Unity 7 crashes.
    /// </summary>
    public static void Step()
    {
        if (settle > 0 && (settle -= Time.unscaledDeltaTime) <= 0) Show();
        // A browser that says no would do it with the next click instead, whatever that one is meant for. So the wish is taken back.
        if (hoping > 0 && (hoping -= Time.unscaledDeltaTime) <= 0 && !Screen.fullScreen) { Screen.fullScreen = false; TrafficStay(); }
        if (frames == 4) TrafficShow();   // an iPhone keeps its launch screen on top until now
        if (++frames % 64 == 0) { wide = 0; if (Hertz != hertz) { hertz = Hertz; rate = Unset; renewed = true; } }   // the window may have been moved to another display
        if (frames < 4 || wish == null) return; if (ours) Watch();
        if (!renewed) return; renewed = false;
        // What was chosen for one display may not be there on another one. It is kept for when that one comes back.
        int now = Rates().Contains(wish.Rate) ? wish.Rate : 0;
        if (now != rate)
        {
            rate = now; hertz = Hertz; bool phone = !Desktop && !Web; QualitySettings.vSyncCount = rate == 0 && !phone ? 1 : 0;
            Application.targetFrameRate = rate > 0 ? rate : phone ? Even(hertz) : -1;
        }
        if (wish.Sharp != sharp && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipe) pipe.renderScale = sharp = wish.Sharp;
    }

    /// <summary>The editor keeps what has been changed in an asset: it gets back what it had.</summary>
    public static void Reset() { rate = Unset; frames = 0; if (sharp != 1 && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipe) pipe.renderScale = sharp = 1; }
}
