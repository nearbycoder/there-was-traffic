using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using Traffic;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

/// <summary>
/// Films the running game picture by picture, with its sound and without a window. However long a picture takes, the film runs at sixty a second.
/// Used for the trailer: start play mode, then Film.Shoot("name", scene). Writes Screenshots/film/name.mp4 and name.wav. Needs ffmpeg.
/// </summary>
public static partial class Film
{
    /// <summary>Pictures a second. Thirty is enough to check a scene.</summary>
    public static int Rate = 60; const BindingFlags Any = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static Process video; static BinaryWriter sound; static RenderTexture flat; static int frames, samples; static double clock; static Action endClock; static bool first;
    static readonly Type ViewType = Type.GetType("UnityEditor.PlayModeView,UnityEditor");
    public static string State = "idle", Notes = "";

    static App A => App.Me; static Board B => A.Board; static Street S => A.Street; static Game G => A.Game;

    // ---- the camera ---------------------------------------------------------------------------

    static RenderTexture Screen1() => ViewType.GetField("m_TargetTexture", Any).GetValue(ViewType.GetMethod("GetMainPlayModeView", Any).Invoke(null, null)) as RenderTexture;

    static void Begin(string name)
    {
        var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Screenshots/film")); Directory.CreateDirectory(dir); var from = Screen1();
        flat = new RenderTexture(from.width, from.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); frames = samples = 0; first = true;
        video = Process.Start(new ProcessStartInfo("/opt/homebrew/bin/ffmpeg", $"-y -loglevel error -f rawvideo -pix_fmt rgba -s {flat.width}x{flat.height} -r {Rate} -i - -c:v libx264 -preset veryfast -crf 9 -pix_fmt yuv444p \"{dir}/{name}.mp4\"") { RedirectStandardInput = true, UseShellExecute = false });
        sound = new BinaryWriter(File.Create($"{dir}/{name}.wav")); sound.Write(new byte[44]);
        // The interface keeps its own time: it has to follow the film as well
        var panel = B.Root.panel; var time = panel.GetType().GetProperty("TimeSinceStartupFunc", Any); clock = (double)panel.GetType().GetMethod("TimeSinceStartupSeconds", Any).Invoke(panel, null); var old = time.GetValue(panel);
        time.SetValue(panel, Delegate.CreateDelegate(time.PropertyType, typeof(Film).GetMethod(nameof(Clock), Any))); endClock = () => time.SetValue(panel, old);
        Time.captureDeltaTime = 1f / Rate; AudioRenderer.Start(); Dev.EachFrame = Frame;
    }

    static double Clock() => clock;

    static void Frame()
    {
        clock += 1.0 / Rate; int n = AudioRenderer.GetSampleCountForCaptureFrame() * 2; using (var part = new NativeArray<float>(n, Allocator.TempJob)) { AudioRenderer.Render(part); if (!first) { foreach (float v in part) sound.Write((short)(Mathf.Clamp(v, -1, 1) * 32767)); samples += n; } }
        if (first) { first = false; return; }       // the game view still shows what was there before
        Graphics.Blit(Screen1(), flat); frames++;
        AsyncGPUReadback.Request(flat, 0, TextureFormat.RGBA32, r => { var a = r.GetData<byte>().ToArray(); video.StandardInput.BaseStream.Write(a, 0, a.Length); });
    }

    static void End()
    {
        Dev.EachFrame = null; AsyncGPUReadback.WaitAllRequests(); video.StandardInput.Close(); video.WaitForExit(); AudioRenderer.Stop(); Time.captureDeltaTime = 0; endClock(); flat.Release();
        int rate = AudioSettings.outputSampleRate, bytes = samples * 2; sound.Seek(0, SeekOrigin.Begin);
        sound.Write(new[] { 'R', 'I', 'F', 'F' }); sound.Write(36 + bytes); sound.Write("WAVEfmt ".ToCharArray()); sound.Write(16); sound.Write((short)1); sound.Write((short)2); sound.Write(rate); sound.Write(rate * 4); sound.Write((short)4); sound.Write((short)16); sound.Write("data".ToCharArray()); sound.Write(bytes); sound.Dispose();
    }

    // ---- the person ---------------------------------------------------------------------------

    static Mouse mouse; static Vector2 at; static bool down; static VisualElement hand;

    static void Person(Vector2 where)
    {
        var set = InputSystem.settings; set.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView; set.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        mouse ??= InputSystem.AddDevice<Mouse>(); mouse.MakeCurrent(); at = where; down = false; hand?.RemoveFromHierarchy(); hand = Ui.Pic("ic_hand", "guide"); B.Root.Add(hand); Put();
    }

    static void Put()
    {
        InputSystem.QueueStateEvent(mouse, new MouseState { position = at, buttons = (ushort)(down ? 1 : 0) });
        var p = B.ToPanel(S.View.ToWorld(at)); float size = down ? 84 : 96, far = down ? 0 : 10; hand.BringToFront(); hand.style.width = size; hand.style.height = size * 1.168f; hand.style.left = p.x - size * .46f + far * .5f; hand.style.top = p.y - size * .30f + far;
    }

    static IEnumerator Go(Vector2 to, float seconds) { var from = at; var bend = new Vector2(-(to - from).y, (to - from).x) * .12f; for (float t = 0; t < 1; t += Time.deltaTime / Mathf.Max(.01f, seconds)) { float e = t * t * (3 - 2 * t); at = Vector2.Lerp(from, to, e) + bend * (e * (1 - e) * 2); Put(); yield return null; } at = to; Put(); yield return null; }
    static IEnumerator Tap(float held = .05f) { down = true; Put(); for (float t = 0; t < held; t += Time.deltaTime) yield return null; down = false; Put(); yield return null; }
    static IEnumerator Rest(float seconds) { for (float t = 0; t < seconds; t += Time.deltaTime) { if (hand != null) Put(); yield return null; } }
    static void Gone() { hand?.RemoveFromHierarchy(); hand = null; at = new Vector2(-400, -400); if (mouse != null) InputSystem.QueueStateEvent(mouse, new MouseState { position = at }); }
    static Vector2 Px(Vector2 world) => S.View.ToScreen(world);
    static Vector2 Px(VisualElement e) { var b = e.worldBound; var w = B.Root.WorldToLocal(b.center); var zero = B.ToPanel(S.View.ToWorld(Vector2.zero)); var one = B.ToPanel(S.View.ToWorld(new Vector2(1000, 1000))); return new Vector2((w.x - zero.x) / (one.x - zero.x) * 1000, (w.y - zero.y) / (one.y - zero.y) * 1000); }

    /// <summary>One beat of the street's tune. Scenes keep time with it, so that the trailer can be cut to the music.</summary>
    public const float Beat = 60f / 104;
    static float Now => frames / (float)Rate;
    static IEnumerator Until(float beat) { while (Now < beat * Beat - .5f / Rate) { if (hand != null) Put(); yield return null; } }
    /// <summary>One press that hits the beat. The hand is down a moment before, as hands are.</summary>
    static IEnumerator Hit(float beat, float held = .07f) { yield return Until(beat); yield return Tap(held); }

    static IEnumerator Press(int times, float gap = .13f) { yield return Go(Px(S.Button.Dome), .18f); for (int i = 0; i < times; i++) { yield return Tap(gap * .45f); yield return Rest(gap * .55f); } }

    /// <summary>Taps the vehicles that wait nearest to the crossing, one after the other.</summary>
    static IEnumerator Open(int count, float quick = .16f)
    {
        for (int i = 0; i < count; i++)
        {
            Ride best = null; for (int l = 0; l < 6; l++) foreach (var r in S.Rides.Waiting(G, l)) if (r.Parked && Mathf.Abs(r.X) < S.View.Right * .92f && (best == null || (Px(r.Middle) - at).sqrMagnitude < (Px(best.Middle) - at).sqrMagnitude)) best = r;
            if (best == null) { yield return Rest(.1f); continue; }
            yield return Go(Px(best.Middle), quick); yield return Tap(.04f);
        }
    }

    /// <summary>Drags across the cargo on the road.</summary>
    static IEnumerator Sweep(float seconds, float quick = .10f)
    {
        down = true; for (float t = 0; t < seconds;)
        {
            Drop best = null; foreach (var d in S.Loot.Drops) if (d.Landed && (best == null || (Px(d.Middle) - at).sqrMagnitude < (Px(best.Middle) - at).sqrMagnitude)) best = d;
            if (best == null) { yield return Rest(.05f); t += .05f; } else { yield return Go(Px(best.Middle), quick); t += quick; }
        }
        down = false; Put();
    }

    // ---- filming ------------------------------------------------------------------------------

    /// <summary>Runs a scene and films it. The scenes are in Film.Scenes.cs.</summary>
    public static string Shoot(string name, float lead = .6f)
    {
        var scene = typeof(Film).GetMethod(name, Any); if (scene == null) return "no scene " + name;
        Dev.Play(0, false, false, false); Time.timeScale = 1; State = "shooting " + name; Dev.Me.StartCoroutine(Roll(name, (IEnumerator)scene.Invoke(null, null), lead)); return State;
    }

    static IEnumerator Roll(string name, IEnumerator scene, float lead)
    {
        // Everything before the first yield of the scene prepares the street; it gets a moment to settle before the camera runs
        Outside(); scene.MoveNext(); for (float t = 0; t < lead; t += Time.deltaTime) yield return null;
        Begin(name); Exception broke = null;
        while (true) { object now; try { if (!scene.MoveNext()) break; now = scene.Current; } catch (Exception e) { broke = e; break; } yield return now; }
        End(); State = broke == null ? $"done {name}: {frames} pictures, {samples / 2f / AudioSettings.outputSampleRate:0.00} s of sound" : "broke: " + broke;
    }

    // ---- single pictures -----------------------------------------------------------------------

    /// <summary>Lets Dev.Robot keep an album: small pictures of the running game in Screenshots/album.</summary>
    public static string Album(int width = 960)
    {
        var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../Screenshots/album")); if (Directory.Exists(dir)) Directory.Delete(dir, true); Directory.CreateDirectory(dir);
        Dev.Snap = name =>
        {
            var from = Screen1(); if (!from) return; var small = RenderTexture.GetTemporary(width, width * from.height / from.width, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear); Graphics.Blit(from, small, new Vector2(1, -1), new Vector2(0, 1)); int w = small.width, h = small.height;
            AsyncGPUReadback.Request(small, 0, TextureFormat.RGBA32, r => { if (r.hasError) return; var data = r.GetData<byte>(); var bytes = ImageConversion.EncodeNativeArrayToJPG(data, UnityEngine.Experimental.Rendering.GraphicsFormat.R8G8B8A8_UNorm, (uint)w, (uint)h, 0, 88); File.WriteAllBytes($"{dir}/{name}.jpg", bytes.ToArray()); bytes.Dispose(); });
            RenderTexture.ReleaseTemporary(small);
        };
        return dir;
    }
}
