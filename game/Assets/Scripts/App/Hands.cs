using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Traffic;

/// <summary>One mouse pointer or finger.</summary>
public sealed class Finger
{
    public int Id; public Vector2 Screen, World, Last, From; public bool Touch, Down, Began, Ended, Used, OnUi, Pressing, OnRoad; public float Held, Beat, Moved;
}

/// <summary>What the player used last. Keys: the arrow keys, which move the glove, and Tab. All other keys go well with a mouse.</summary>
public enum Grip { Mouse, Touch, Keys, Pad }

/// <summary>Reads mouse, touch, keyboard and controller.</summary>
public sealed class Hands
{
    const int Max = 10;
    const float Wait = .38f, Again = .115f;   // a direction that is held: the second step, and all others
    const float Alone = 4;   // a mouse that has not been touched for so long is probably not there
    const float Calm = .35f;   // the hand that has not pressed the button for so long has stopped hammering on it
    static readonly Key[] yes = { Key.Space, Key.Enter, Key.NumpadEnter }, arrows = { Key.UpArrow, Key.DownArrow, Key.LeftArrow, Key.RightArrow };
    static readonly PadKey[] sides = { PadKey.Up, PadKey.Down, PadKey.Left, PadKey.Right };
    readonly Finger[] fingers = new Finger[Max + 1];
    bool spentKeys = true, spentArrows = true, keys, steering, tabbed, met; Vector2Int walking; float next, nudged, late, typed = 9, tapped = 9, unused;

    /// <summary>A phone or a tablet, made for fingers. Whoever connects a mouse gets a pointer from the system, and that one cannot be hidden.</summary>
#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern int TrafficFingers();
    public static readonly bool Fingers = Application.isMobilePlatform || TrafficFingers() > 0;   // an iPad says that it is a Mac
#else
    public static readonly bool Fingers = Application.isMobilePlatform;
#endif

    /// <summary>Somebody uses a mouse, and its pointer is in the picture. Only then can the game draw a pointer of its own.</summary>
    public bool Over { get; private set; }
    /// <summary>Where on the street that pointer was, in the one frame in which keys or a controller take over from the mouse. Their glove goes on from there.</summary>
    public Vector2? Handed { get; private set; }
    /// <summary>The window of the game is the one in front. While it is not, the game does not hear of the mouse.</summary>
    public Func<bool> Focus = () => Arrow.InFront;

    /// <summary>Says whether the interface is in the way at a screen position.</summary>
    public Func<Vector2, bool> OverUi = _ => false;

    /// <summary>The player is still finding out how everything works. Whoever does that with the keys alone gets to see the ones that take the place of a mouse.</summary>
    public bool Learning;

    public readonly Pad Pad = new();
    public Grip Grip { get; private set; }
    /// <summary>There is no pointer: a glove picks things up on the street, and a ring goes from button to button in the menus.</summary>
    public bool Steers => Grip is Grip.Pad or Grip.Keys;

    /// <summary>Space, Enter, a letter or the A button went down this frame, or is being held: it presses the big button.</summary>
    public bool KeyBegan { get; private set; }
    public bool KeyHeld { get; private set; }
    /// <summary>The same for the menus, where letters do nothing.</summary>
    public bool Ok { get; private set; }
    public bool OkHeld { get; private set; }
    /// <summary>Opens the nearest vehicle.</summary>
    public bool Grab { get; private set; }
    public bool GrabHeld { get; private set; }
    /// <summary>Out of a menu, and the settings.</summary>
    public bool Back { get; private set; }
    public bool Menu { get; private set; }
    /// <summary>The side of the cross that went down this frame, or the arrow key if Shift is held, too. On the street it opens the menus.</summary>
    public PadKey Cross { get; private set; }
    /// <summary>A number key that went down this frame, 1 to 9, otherwise 0.</summary>
    public int Digit { get; private set; }
    /// <summary>Where the glove should go, with a length of 0 to 1.</summary>
    public Vector2 Stick { get; private set; }
    /// <summary>One step in a menu, up being positive. A direction that is held steps again and again; Fresh says whether this is the first step.</summary>
    public Vector2Int Way { get; private set; }
    public bool Fresh { get; private set; }
    public float LastInput { get; private set; }

    /// <param name="grip">what the player has been using until now</param>
    public Hands(Grip grip = Grip.Mouse) { for (int i = 0; i <= Max; i++) fingers[i] = new Finger { Id = i, Touch = i > 0 }; Grip = grip == Grip.Mouse && Fingers ? Grip.Touch : grip; Meet(); }

    /// <summary>
    /// Android's Back key sits on a keyboard of its own, and down and up come in the same moment. A key notices something that short only if it has been asked before, so
    /// the keyboards are asked as soon as they are there. Otherwise the first Back of every game would do nothing.
    /// </summary>
    static void Meet()
    {
#if UNITY_ANDROID
        static void Ask(InputDevice device) { if (device is Keyboard k) _ = k.escapeKey.wasPressedThisFrame; }
        foreach (var device in InputSystem.devices) Ask(device); InputSystem.onDeviceChange += (device, change) => { if (change == InputDeviceChange.Added) Ask(device); };
#endif
    }

    /// <summary>The mouse (index 0, when there is one) and all fingers on the screen.</summary>
    public ReadOnlySpan<Finger> All => fingers;

    /// <summary>
    /// What is held down now counts for nothing until it has been let go. For the moment in which a menu opens or closes. With the mouse in the other hand the keys
    /// mean nothing in a menu, so they need not be let go.
    /// </summary>
    public void Settle() { Pad.Settle(); spentKeys = keys && Steers; spentArrows = steering; Way = walking = default; KeyBegan = KeyHeld = Ok = OkHeld = Grab = GrabHeld = Back = Menu = Hammering = false; Digit = 0; Cross = PadKey.None; }

    /// <summary>A menu opens. Whoever was hammering on the big button just now does not mean the menu with that: it only listens once the hand has rested.</summary>
    public void Open() { Settle(); Hammering = Rested < Calm * 2; }
    /// <summary>Somebody is still hammering on the button although there is a menu in front of it by now.</summary>
    public bool Hammering { get; private set; }
    /// <summary>A finger or the mouse has pressed the big button.</summary>
    public void Pressed() => tapped = 0;
    /// <summary>How long the big button has been left alone by everything that could also press something in a menu. Keys only do that without a mouse.</summary>
    float Rested => Mathf.Min(tapped, Steers ? typed : tapped);

    public void Step(View view, float dt)
    {
        Pad.Step(); var was = Grip; bool touching = Touch(view, dt, out bool touched), pointing = Point(view, dt, touching), typing = Type(dt);
        // What has just been done counts more than what goes on: a stick that is held, or a hand that lies on the glass.
        Grip = Pad.Pressed ? Grip.Pad : touched ? Grip.Touch : pointing ? Grip.Mouse : Pad.Used ? Grip.Pad : touching ? Grip.Touch : steering && !spentArrows || tabbed || typing && Learning && unused > Alone && KeyBegan ? Grip.Keys : typing && Grip == Grip.Pad || Pad.Lost && Grip == Grip.Pad ? Fingers ? Grip.Touch : Grip.Mouse : Grip;
        unused = pointing || touching ? 0 : unused + dt; Handed = Over && Steers ? fingers[0].World : null; Over = Grip == Grip.Mouse && Near(fingers[0].Screen); if (Grip != was) { nudged = 0; if (was == Grip.Pad) Pad.Leave(); } Walk(); if (KeyBegan || KeyHeld || Pad.Used) LastInput = Time.unscaledTime;
    }

    // ---- mouse and fingers --------------------------------------------------------------------

    bool Touch(View view, float dt, out bool fresh)
    {
        var touch = Touchscreen.current; bool any = false; fresh = false;
        for (int i = 1; i <= Max; i++)
        {
            var f = fingers[i]; f.Began = f.Ended = false;
            TouchControl t = touch != null && i - 1 < touch.touches.Count ? touch.touches[i - 1] : null;
            // A quick tap can begin and end within one frame: it still counts as down for that frame
            var phase = t?.phase.ReadValue() ?? TouchPhase.None; bool down = phase is TouchPhase.Began or TouchPhase.Moved or TouchPhase.Stationary || t != null && t.press.wasPressedThisFrame;
            if (down) { any = true; Move(f, t.position.ReadValue(), view, !f.Down); }
            Press(f, down, dt); fresh |= f.Began;
        }
        return any;
    }

    /// <summary>True when somebody means to use the mouse. A controller that buzzes on the same table moves it a little, too.</summary>
    bool Point(View view, float dt, bool touching)
    {
        var mouse = Mouse.current; var m = fingers[0]; m.Began = m.Ended = false; if (mouse == null || touching) { Press(m, false, dt); return false; }
        var p = mouse.position.ReadValue(); float moved = (p - m.Screen).magnitude; met |= p != Vector2.zero; if (moved > .7f && !Steers) LastInput = Time.unscaledTime;
        // The place may be known one frame before the movement.
        bool real = mouse.delta.ReadValue().sqrMagnitude > 0; nudged = Mathf.Max(0, nudged - 60 * dt) + (real ? moved + late : 0); late = real ? 0 : moved;
        Move(m, p, view, false); Press(m, mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame, dt);
        return m.Began || mouse.rightButton.wasPressedThisFrame || mouse.scroll.ReadValue().sqrMagnitude > 0 || real && nudged > (Steers ? 14 : .7f);
    }

    /// <summary>
    /// Whether the pointer is in the picture, and the game hears of everything it does. The edges belong to it: on a Mac the uppermost row of a display is Screen.height. Before the mouse
    /// has moved for the first time nobody knows where it is, and that looks like the corner.
    /// </summary>
    bool Near(Vector2 at) => met && at.x >= 0 && at.y >= 0 && at.x <= Screen.width && at.y <= Screen.height && Focus() && !Fingers;

#if (UNITY_STANDALONE_OSX || UNITY_STANDALONE_WIN) && !UNITY_EDITOR
    /// <summary>
    /// What the mouse has done is collected before the game waits for the display to be ready for the next picture. Asked again afterwards, it is where the hand is now, and everything that
    /// follows it lags behind less. Not while a button is held: the answer knows only real mice, and whoever plays from another computer would have to let go of it.
    /// </summary>
    [RuntimeInitializeOnLoadMethod] static void Follow() => InputSystem.onBeforeUpdate += () => { if (Arrow.InFront && !Arrow.Holds && Mouse.current is { added: true, enabled: true } m && !m.leftButton.isPressed) InputSystem.TrySyncDevice(m); };
#endif

    void Move(Finger f, Vector2 screen, View view, bool jump)
    {
        f.Screen = screen; var w = view.ToWorld(screen); f.Last = jump ? w : f.World; f.Moved = (w - f.Last).magnitude; f.World = w;
    }

    void Press(Finger f, bool down, float dt)
    {
        if (down && !f.Down) { f.Began = true; f.Held = 0; f.Used = false; f.Pressing = false; f.Beat = 0; f.OnUi = OverUi(f.Screen) || !f.Touch && Steers; if (Hammering && tapped < Calm) tapped = 0; }   // the first click only brings the pointer back
        // Pressing is still true in the frame in which the finger leaves, so that letting go of the button does nothing else
        if (!down) { if (f.Down) f.Ended = true; else f.Pressing = false; }
        if (down) { f.Held += dt; LastInput = Time.unscaledTime; } else if (!f.Ended) f.OnUi = !f.Touch && OverUi(f.Screen);
        f.Down = down;
    }

    // ---- keys and buttons ---------------------------------------------------------------------

    /// <summary>Everything that has only two states, from the keyboard and from the controller. True when a key went down.</summary>
    bool Type(float dt)
    {
        var k = Keyboard.current; bool ok = false, held = false, letter = false, letters = false, tab = false, tabs = false, esc = false, typing = false, shift = false; Digit = 0; Cross = PadKey.None; var v = Vector2.zero;
        if (k != null)
        {
            typing = k.anyKey.wasPressedThisFrame; esc = k.escapeKey.wasPressedThisFrame; shift = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
            // Part of a shortcut: not for us.
            if (!(k.leftCtrlKey.isPressed || k.rightCtrlKey.isPressed || k.leftMetaKey.isPressed || k.rightMetaKey.isPressed || k.leftAltKey.isPressed || k.rightAltKey.isPressed))
            {
                foreach (var key in yes) { ok |= k[key].wasPressedThisFrame; held |= k[key].isPressed; }
                for (var key = Key.A; key <= Key.Z; key++) { letter |= k[key].wasPressedThisFrame; letters |= k[key].isPressed; }
                tab = k.tabKey.wasPressedThisFrame; tabs = k.tabKey.isPressed;
                for (int i = 0; i < 9; i++) if (k[Key.Digit1 + i].wasPressedThisFrame || k[Key.Numpad1 + i].wasPressedThisFrame) Digit = i + 1;
                if (Down(k, 0)) v.y++; if (Down(k, 1)) v.y--; if (Down(k, 2)) v.x--; if (Down(k, 3)) v.x++; if (shift) for (int i = 0; i < 4; i++) if (k[arrows[i]].wasPressedThisFrame) Cross |= sides[i];
            }
        }
        tabbed = tab; keys = held || letters || tabs; spentKeys &= keys; steering = v != Vector2.zero; spentArrows &= steering; if (spentArrows || shift) v = Vector2.zero; Cross |= Pad.Fresh(PadKey.Up | PadKey.Down | PadKey.Left | PadKey.Right);
        if (Rested >= Calm) Hammering = false; Ok = ok || Pad.Began(PadKey.A); OkHeld = held && !spentKeys || Pad.Holds(PadKey.A); typed = Ok || held || Pad.Down(PadKey.A) ? 0 : typed + dt; tapped += dt; if (Hammering) Ok = OkHeld = false;
        KeyBegan = Ok || letter; KeyHeld = OkHeld || letters && !spentKeys;
        Grab = tab || Pad.Began(PadKey.X | PadKey.Rt); GrabHeld = tabs && !spentKeys || Pad.Holds(PadKey.X | PadKey.Rt); Back = esc || Pad.Began(PadKey.B); Menu = esc || Pad.Began(PadKey.Menu);
        Stick = v != Vector2.zero ? v.normalized : Pad.Stick; return typing;
        bool Down(Keyboard k, int i) => k[arrows[i]].isPressed || k[arrows[i]].wasPressedThisFrame;
    }

    /// <summary>The cross, the stick and the arrow keys walk through the menus, always along one axis.</summary>
    void Walk()
    {
        var to = new Vector2Int((Pad.Holds(PadKey.Right) ? 1 : 0) - (Pad.Holds(PadKey.Left) ? 1 : 0), (Pad.Holds(PadKey.Up) ? 1 : 0) - (Pad.Holds(PadKey.Down) ? 1 : 0)); if (to.x != 0) to.y = 0;
        if (to == default && Stick.magnitude > (walking == default ? .55f : .38f))
        {
            // On the way round from one direction to the next the stick belongs to the old one a little longer.
            float x = Mathf.Abs(Stick.x) * (walking.x != 0 ? 1.35f : 1), y = Mathf.Abs(Stick.y) * (walking.y != 0 ? 1.35f : 1); to = x > y ? new Vector2Int(Stick.x > 0 ? 1 : -1, 0) : new Vector2Int(0, Stick.y > 0 ? 1 : -1);
        }
        Way = default; Fresh = to != walking; if (to == default) { walking = to; return; }
        // When the game has been stuck for a moment, the steps it has missed are not made up for.
        if (Fresh) { walking = Way = to; next = Wait; } else if ((next -= Mathf.Min(Time.unscaledDeltaTime, Again)) <= 0) { Way = to; next += Again; }
    }
}
