#if UNITY_EDITOR || TWT_DEV
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Traffic;

/// <summary>A controller that is only imagined, and a keyboard, a mouse and a finger, too: for testing. The game cannot tell them from real ones.</summary>
public sealed partial class Dev
{
    static Gamepad pad; static Vector2 rest, restLook; static GamepadState state; static Keyboard keys; static Mouse mouse; static Touchscreen glass; static Vector2 pointer; Coroutine thumbs;
    /// <summary>It is still working through its orders.</summary>
    public static bool Busy => Me && Me.thumbs != null;

    public static string Plug() { if (pad is not { added: true }) state = default; return Here(ref pad).name; }
    public static void Unplug() { if (pad is { added: true }) InputSystem.RemoveDevice(pad); pad = null; }

    /// <summary>Adds the device if it is not there yet. It also works while nobody looks at the window.</summary>
    static T Here<T>(ref T device) where T : InputDevice
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        if (device is { added: true }) return device;
        // The editor keeps imagined things over a recompilation. This one takes the place of the last.
        foreach (var old in new List<InputDevice>(InputSystem.devices)) if (!old.native && old is T) InputSystem.RemoveDevice(old);
        device = InputSystem.AddDevice<T>("Imagined " + typeof(T).Name); device.MakeCurrent(); return device;
    }

    static readonly (PadKey, GamepadButton)[] printed =
    {
        (PadKey.A, GamepadButton.South), (PadKey.B, GamepadButton.East), (PadKey.X, GamepadButton.West), (PadKey.Y, GamepadButton.North), (PadKey.Lb, GamepadButton.LeftShoulder), (PadKey.Rb, GamepadButton.RightShoulder),
        (PadKey.View, GamepadButton.Select), (PadKey.Menu, GamepadButton.Start), (PadKey.Up, GamepadButton.DpadUp), (PadKey.Down, GamepadButton.DpadDown), (PadKey.Left, GamepadButton.DpadLeft), (PadKey.Right, GamepadButton.DpadRight)
    };

    /// <summary>Holds exactly these buttons down, written as in PadKey with a + between them.</summary>
    public static void Hold(string keys) { var all = PadKey.None; foreach (var k in keys.Split('+', StringSplitOptions.RemoveEmptyEntries)) all |= Enum.Parse<PadKey>(k, true); Hold(all); }

    static void Hold(PadKey keys)
    {
        state = new GamepadState { leftStick = state.leftStick, rightStick = state.rightStick, leftTrigger = (keys & PadKey.Lt) != 0 ? 1 : 0, rightTrigger = (keys & PadKey.Rt) != 0 ? 1 : 0 };
        foreach (var (key, button) in printed) if ((keys & key) != 0) state = state.WithButton(button); Send();
    }

    public static void Stick(float x, float y) { state.leftStick = new Vector2(x, y); Send(); }
    public static void Look(float x, float y) { state.rightStick = new Vector2(x, y); Send(); }
    static void Send() { Plug(); InputSystem.QueueStateEvent(pad, state); }

#if TWT_DEV
    /// <summary>Test builds write down which controllers they see and what they take their buttons for. Those on a computer are given orders for the imagined controller in TWT_THUMBS and leave their pictures in the folder TWT_SHOTS.</summary>
    IEnumerator Start()
    {
        string orders = Environment.GetEnvironmentVariable("TWT_THUMBS"), shots = Environment.GetEnvironmentVariable("TWT_SHOTS");
        if (!string.IsNullOrEmpty(shots)) Snap = name =>
        {
            var d = Screen.mainWindowDisplayInfo; Debug.Log($"[window] {name}: {Screen.width} × {Screen.height}, {Screen.fullScreenMode}, at {Screen.mainWindowPosition}, display {d.name} {d.width} × {d.height}, free {d.workArea}, now {Screen.currentResolution}, system {Display.main.systemWidth} × {Display.main.systemHeight}, dpi {Screen.dpi}");
            Photo($"{shots}/{name}.ppm");
        };
        if (!string.IsNullOrEmpty(orders)) Thumbs(orders);
        foreach (var d in InputSystem.devices) Tell(d, "is here"); InputSystem.onDeviceChange += (d, change) => Tell(d, change.ToString()); Vector2 stick = default, look = default, spot = default; string pointer = ""; float told = 0;
        for (; ; stick = A.Hands.Pad.Stick, look = A.Hands.Pad.Look)
        {
            yield return null; if (A == null) continue; Pointer(); var p = A.Hands.Pad; var fresh = p.Fresh((PadKey)~0); if (fresh != 0) Debug.Log("[pad] " + fresh);
            if (p.Stick.magnitude > .8f != stick.magnitude > .8f) Debug.Log("[pad] stick " + p.Stick); if (p.Look.magnitude > .8f != look.magnitude > .8f) Debug.Log("[pad] right stick " + p.Look);
        }
        // Who shows where the mouse is, what the window says about itself, and where the game believes the mouse to be.
        void Pointer()
        {
            var (glove, arrow) = MouseGlove.Who(A.Hands, A.Settings.Pointer); var at = A.Hands.All[0].Screen; string now = $"{(A.Board.Mouse.Here ? "glove" : glove ? "no glove because of the arrow" : arrow ? "arrow" : "nobody")}, {A.Hands.Grip}, window {(Application.isFocused ? "in front" : "behind")}, arrow {(UnityEngine.Cursor.visible ? "on" : "off")}";
            if (now == pointer && (at == spot || Time.unscaledTime < told)) return; pointer = now; spot = at; told = Time.unscaledTime + .1f; Debug.Log($"[mouse] {Time.unscaledTime:0.00} at {at.x:0} {at.y:0} of {Screen.width} {Screen.height}: {now}");
        }
        // The simplest picture file there is: it needs no module of Unity that the game would not have otherwise.
        static void Photo(string path)
        {
            var t = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, t.width, t.height), 0, 0); var all = t.GetRawTextureData(); int row = t.width * 3;
            using var file = System.IO.File.Create(path); file.Write(System.Text.Encoding.ASCII.GetBytes($"P6 {t.width} {t.height} 255\n")); for (int y = t.height - 1; y >= 0; y--) file.Write(all, y * row, row); Destroy(t);
        }
        static void Tell(InputDevice d, string how) { if (d is Gamepad or Joystick) Debug.Log($"[pad] {d.name} {how}: {d.layout} of {d.GetType().Name}, {d.description.interfaceName} {d.description.deviceClass} {d.description.manufacturer} {d.description.product}, {string.Join(" ", new List<InputControl>(d.children).ConvertAll(c => c.name))}"); }
    }
#endif

    /// <summary>Where the ring is and what the open sheet thinks, in one line.</summary>
    public static string Where()
    {
        var g = A.Game; var sheet = A.Board.Open; var on = A.Board.Ring.On; var all = new List<Stop>(); sheet?.Stops(all);
        string s = $"{A.Hands.Grip} | {sheet?.GetType().Name ?? "street"} | ring {(on == null ? "-" : string.Join(".", on.At.GetClasses()) + " '" + string.Join(" ", on.At.Query<Label>().ToList().ConvertAll(l => l.text).FindAll(t => t.Length > 0)) + "'")} of {all.Count} | run {g.S.Run} lettuce {Num.Short(g.S.Lettuce)} patience {g.S.Patience}";
        if (sheet is ShellSheet && Peek(sheet, "stage") is ShellStage stage) s += $" | node {stage.Chosen?.Data.Def.Id} level {stage.Chosen?.Data.Level} free {stage.Free} zoom {Peek(stage, "wantZoom")}";
        return s;
    }

    static object Peek(object of, string field) => of.GetType().GetField(field, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(of);

    static void Type(params Key[] down) => InputSystem.QueueStateEvent(Here(ref keys), new KeyboardState(down));
    static void Point(Vector2 to, bool down, float wheel = 0) { InputSystem.QueueStateEvent(Here(ref mouse), new MouseState { position = to, delta = to - pointer, scroll = new Vector2(0, wheel) }.WithButton(MouseButton.Left, down)); pointer = to; }
    static void Finger(Vector2 at, TouchPhase phase) { InputSystem.QueueStateEvent(Here(ref glass), new TouchState { touchId = 1, phase = phase, position = at, delta = at - pointer, pressure = 1 }); pointer = at; }
    /// <summary>Places are given in parts of the picture, from its upper left corner.</summary>
    static Vector2 Spot(float x, float y) => new(x * Screen.width, (1 - y) * Screen.height);

    /// <summary>
    /// Works through orders like "a .1; wait .3; x+rt .2; stick 1 0 .5; look 0 -1 1; shot name; unplug". Buttons and sticks are let go after so many seconds.
    /// Other things: "key Tab .1", "mouse .5 .9 .3" (moves there in so many seconds), "click .5 .9 1", "drag .3 .6 .7 .6 1" with the mouse,
    /// "touch .5 .9 1", "sweep .3 .6 .7 .6 1" with a finger.
    /// </summary>
    public static string Thumbs(string orders)
    {
        if (!Me) Play(0, false, false, false); if (Me.thumbs != null) Me.StopCoroutine(Me.thumbs); Plug(); Me.thumbs = Me.StartCoroutine(Me.Work(orders)); return "ok";
    }

    IEnumerator Work(string orders)
    {
        foreach (var order in orders.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var w = order.Split(' ', StringSplitOptions.RemoveEmptyEntries); if (w.Length == 0) continue; float N(int i, float otherwise) => i < w.Length ? float.Parse(w[i], CultureInfo.InvariantCulture) : otherwise;
            switch (w[0])
            {
                case "wait": yield return new WaitForSecondsRealtime(N(1, .3f)); break;
                case "stick": Stick(N(1, 0), N(2, 0)); yield return new WaitForSecondsRealtime(N(3, .3f)); Stick(rest.x, rest.y); yield return null; break;
                case "look": Look(N(1, 0), N(2, 0)); yield return new WaitForSecondsRealtime(N(3, .3f)); Look(restLook.x, restLook.y); yield return null; break;
                // A worn controller: this is where its sticks stay when nobody touches them.
                case "rest": rest = new(N(1, 0), N(2, 0)); restLook = new(N(3, 0), N(4, 0)); Stick(rest.x, rest.y); Look(restLook.x, restLook.y); yield return null; break;
                case "hang": System.Threading.Thread.Sleep((int)N(1, 700)); break;
                case "shot": yield return new WaitForEndOfFrame(); Snap?.Invoke(w[1]); break;
                case "unplug": Unplug(); yield return null; break;
                case "size": Screen.SetResolution((int)N(1, 1280), (int)N(2, 720), FullScreenMode.Windowed); yield return null; break;
                case "move": yield return Screen.MoveMainWindowTo(Screen.mainWindowDisplayInfo, new Vector2Int((int)N(1, 0), (int)N(2, 0))); break;
                case "key": Type(Array.ConvertAll(w[1].Split('+'), k => Enum.Parse<Key>(k, true))); yield return new WaitForSecondsRealtime(N(2, .06f)); Type(); yield return null; break;
                case "mouse": { Vector2 from = pointer, to = Spot(N(1, .5f), N(2, .5f)); for (float t = 0, all = N(3, .2f); t < all; t += Time.unscaledDeltaTime) { Point(Vector2.Lerp(from, to, t / all), false); yield return null; } Point(to, false); yield return null; break; }
                case "wheel": Point(pointer, false, N(1, -1)); yield return null; Point(pointer, false); break;
                case "click": { var at = Spot(N(1, .5f), N(2, .5f)); Point(at, false); yield return null; Point(at, true); yield return new WaitForSecondsRealtime(N(3, .06f)); Point(at, false); yield return null; break; }
                case "drag": { Vector2 from = Spot(N(1, 0), N(2, 0)), to = Spot(N(3, 0), N(4, 0)); Point(from, false); yield return null; Point(from, true); yield return null; for (float t = 0, all = N(5, .5f); t < all; t += Time.unscaledDeltaTime) { Point(Vector2.Lerp(from, to, t / all), true); yield return null; } Point(to, true); yield return new WaitForSecondsRealtime(N(6, 0)); Point(to, false); yield return null; break; }
                case "touch": { var at = Spot(N(1, .5f), N(2, .5f)); pointer = at; Finger(at, TouchPhase.Began); yield return new WaitForSecondsRealtime(N(3, .06f)); Finger(at, TouchPhase.Ended); yield return null; break; }
                case "sweep": { Vector2 from = Spot(N(1, 0), N(2, 0)), to = Spot(N(3, 0), N(4, 0)); pointer = from; Finger(from, TouchPhase.Began); yield return null; for (float t = 0, all = N(5, .5f); t < all; t += Time.unscaledDeltaTime) { Finger(Vector2.Lerp(from, to, t / all), TouchPhase.Moved); yield return null; } Finger(to, TouchPhase.Ended); yield return null; break; }
                default: Hold(w[0]); yield return new WaitForSecondsRealtime(N(1, .06f)); Hold(""); yield return null; break;
            }
        }
        thumbs = null;
    }
}
#endif
