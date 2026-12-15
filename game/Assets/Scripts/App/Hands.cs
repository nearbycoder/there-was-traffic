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

/// <summary>Reads mouse, touch, keyboard and gamepad.</summary>
public sealed class Hands
{
    const int Max = 10;
    readonly Finger[] fingers = new Finger[Max + 1];
    /// <summary>Says whether the interface is in the way at a screen position.</summary>
    public Func<Vector2, bool> OverUi = _ => false;

    /// <summary>Space, Enter, a letter key or a gamepad button went down this frame, or is being held.</summary>
    public bool KeyBegan { get; private set; }
    public bool KeyHeld { get; private set; }
    public bool Back { get; private set; }
    /// <summary>A number key that went down this frame, 1 to 9, otherwise 0.</summary>
    public int Digit { get; private set; }
    public bool UsedTouch { get; private set; }
    public float LastInput { get; private set; }

    public Hands() { for (int i = 0; i <= Max; i++) fingers[i] = new Finger { Id = i, Touch = i > 0 }; }

    /// <summary>The mouse (index 0, when there is one) and all fingers on the screen.</summary>
    public ReadOnlySpan<Finger> All => fingers;

    public void Step(View view, float dt)
    {
        var touch = Touchscreen.current; bool touching = false;
        for (int i = 1; i <= Max; i++)
        {
            var f = fingers[i]; f.Began = f.Ended = false;
            TouchControl t = touch != null && i - 1 < touch.touches.Count ? touch.touches[i - 1] : null;
            // A quick tap can begin and end within one frame: it still counts as down for that frame
            var phase = t?.phase.ReadValue() ?? TouchPhase.None; bool down = phase is TouchPhase.Began or TouchPhase.Moved or TouchPhase.Stationary || t != null && t.press.wasPressedThisFrame;
            if (down) { UsedTouch = true; touching = true; Move(f, t.position.ReadValue(), view, !f.Down); }
            Press(f, down, dt);
        }
        var mouse = Mouse.current; var m = fingers[0]; m.Began = m.Ended = false;
        if (mouse != null && !touching)
        {
            var p = mouse.position.ReadValue(); bool moved = (p - m.Screen).sqrMagnitude > .5f; if (moved) LastInput = Time.unscaledTime;
            if (moved && UsedTouch && mouse.delta.ReadValue().sqrMagnitude > 0) UsedTouch = false;
            Move(m, p, view, false); Press(m, mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame, dt);
        }
        else Press(m, false, dt);

        KeyBegan = KeyHeld = Back = false; Digit = 0; var k = Keyboard.current;
        if (k != null)
        {
            KeyBegan = k.spaceKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame; KeyHeld = k.spaceKey.isPressed || k.enterKey.isPressed || k.numpadEnterKey.isPressed;
            for (var key = Key.A; key <= Key.Z; key++) { var c = k[key]; if (c.wasPressedThisFrame) KeyBegan = true; if (c.isPressed) KeyHeld = true; }
            if (k.leftCtrlKey.isPressed || k.leftMetaKey.isPressed || k.rightMetaKey.isPressed || k.leftAltKey.isPressed) KeyBegan = KeyHeld = false;
            Back = k.escapeKey.wasPressedThisFrame; for (int i = 0; i < 9; i++) if (k[Key.Digit1 + i].wasPressedThisFrame || k[Key.Numpad1 + i].wasPressedThisFrame) Digit = i + 1;
        }
        var pad = Gamepad.current; if (pad != null) { KeyBegan |= pad.buttonSouth.wasPressedThisFrame; KeyHeld |= pad.buttonSouth.isPressed; Back |= pad.buttonEast.wasPressedThisFrame; }
        if (KeyBegan || KeyHeld) LastInput = Time.unscaledTime;
    }

    void Move(Finger f, Vector2 screen, View view, bool jump)
    {
        f.Screen = screen; var w = view.ToWorld(screen); f.Last = jump ? w : f.World; f.Moved = (w - f.Last).magnitude; f.World = w;
    }

    void Press(Finger f, bool down, float dt)
    {
        if (down && !f.Down) { f.Began = true; f.Held = 0; f.Used = false; f.Pressing = false; f.Beat = 0; f.OnUi = OverUi(f.Screen); }
        // Pressing is still true in the frame in which the finger leaves, so that letting go of the button does nothing else
        if (!down) { if (f.Down) f.Ended = true; else f.Pressing = false; }
        if (down) { f.Held += dt; LastInput = Time.unscaledTime; } else if (!f.Ended) f.OnUi = !f.Touch && OverUi(f.Screen);
        f.Down = down;
    }
}
