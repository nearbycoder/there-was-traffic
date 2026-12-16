using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Traffic;

/// <summary>The buttons of a controller, by what is printed on them.</summary>
[Flags]
public enum PadKey { None = 0, A = 1, B = 2, X = 4, Y = 8, Lb = 16, Rb = 32, Lt = 64, Rt = 128, View = 256, Menu = 512, Up = 1024, Down = 2048, Left = 4096, Right = 8192 }

/// <summary>Reads the controller. Whatever make it is, its buttons and sticks have the same names here.</summary>
public sealed class Pad
{
    // A stick that lies still is never quite in the middle, a worn one less than others, and one at its edge is never quite at 1.
    const float Rest = .26f, Full = .94f, Squeeze = .35f, Meant = .30f;

    // Whatever is down when the game begins does not count until it has been let go: it may have been for something else.
    PadKey held = (PadKey)~0, before, spent = (PadKey)~0; InputDevice of; Plain plain; bool spentStick; Vector2 stick, look, idle, idleLook;

    /// <summary>One is connected. A browser tells only after the first button.</summary>
    public bool Here => of != null;
    /// <summary>The one in use, if it is one that can shake.</summary>
    public Gamepad Device => of as Gamepad;
    /// <summary>The one in use has just been unplugged, or its battery is empty.</summary>
    public bool Lost { get; private set; }
    /// <summary>Somebody has just pressed a button.</summary>
    public bool Pressed => (held & ~before) != 0;
    /// <summary>Somebody has just pressed a button, or moves a stick.</summary>
    public bool Used { get; private set; }
    /// <summary>The left and the right stick, with a length of 0 to 1.</summary>
    public Vector2 Stick { get; private set; }
    public Vector2 Look { get; private set; }

    /// <summary>Which of these buttons went down in this frame.</summary>
    public PadKey Fresh(PadKey keys) => held & ~before & keys;
    public bool Began(PadKey keys) => Fresh(keys) != 0;
    public bool Holds(PadKey keys) => (held & ~spent & keys) != 0;
    /// <summary>The same, even if it counts for nothing.</summary>
    public bool Down(PadKey keys) => (held & keys) != 0;

    /// <summary>What is held down now counts for nothing until it has been let go.</summary>
    public void Settle() { spent = before = held; spentStick = Stick.magnitude > Meant; }

    /// <summary>
    /// The player has taken something else. The controller may be lying on its stick, or the stick is worn out and never comes back to the middle: wherever it is now
    /// counts for nothing until somebody moves it.
    /// </summary>
    public void Leave() { idle = stick; idleLook = look; }

    public void Step()
    {
        var now = Which(); Lost = of != null && now == null;
        // Linux calls some things a gamepad but gives their buttons names of its own.
        if (now != of) { of = now; idle = idleLook = Vector2.zero; plain = now is Joystick || now?.TryGetChildControl("Stick") != null ? new Plain(now) : null; }
        before = held; held = PadKey.None; Stick = Look = Vector2.zero;
        if (plain != null) plain.Read(this); else if (now is Gamepad pad) Read(pad);
        stick = Stick; look = Look; Stick = Awake(stick, ref idle); Look = Awake(look, ref idleLook); Used = Pressed || Stick.magnitude > Meant || Look.magnitude > Meant;
        spent &= held; if (spentStick) { spentStick = Stick.magnitude > Meant; Stick = Vector2.zero; }
    }

    static Vector2 Awake(Vector2 now, ref Vector2 idle)
    {
        if (idle == Vector2.zero) return now; if (now != Vector2.zero && (now - idle).magnitude <= Meant) return Vector2.zero; idle = Vector2.zero; return now;
    }

    /// <summary>The controller in use stays in use. Another one takes over when somebody presses something on it, not because it lies on the same table and its stick trembles.</summary>
    InputDevice Which()
    {
        foreach (var p in Gamepad.all) if (p != of && of != null && Wakes(p)) return p; foreach (var j in Joystick.all) if (j != of && of != null && Wakes(j)) return j;
        return of is { added: true } ? of : (InputDevice)Gamepad.current ?? Joystick.current;
    }

    static bool Wakes(InputDevice d)
    {
        if (!d.wasUpdatedThisFrame) return false; foreach (var c in d.allControls) if (c is ButtonControl { synthetic: false } b && b.wasPressedThisFrame) return true;
        return d is Gamepad g && (Pushed(g.leftStick) || Pushed(g.rightStick));
        static bool Pushed(Vector2Control s) => s.ReadValue().magnitude > Meant && s.ReadValueFromPreviousFrame().magnitude <= Meant;
    }

    void Read(Gamepad p)
    {
        Put(PadKey.A, p.buttonSouth); Put(PadKey.B, p.buttonEast); Put(PadKey.X, p.buttonWest); Put(PadKey.Y, p.buttonNorth); Put(PadKey.Lb, p.leftShoulder); Put(PadKey.Rb, p.rightShoulder); Put(PadKey.View, p.selectButton); Put(PadKey.Menu, p.startButton);
        Put(PadKey.Up, p.dpad.up); Put(PadKey.Down, p.dpad.down); Put(PadKey.Left, p.dpad.left); Put(PadKey.Right, p.dpad.right);
        Put(PadKey.Lt, p.leftTrigger.ReadValue() > Squeeze); Put(PadKey.Rt, p.rightTrigger.ReadValue() > Squeeze); Stick = Round(p.leftStick.ReadUnprocessedValue()); Look = Round(p.rightStick.ReadUnprocessedValue());
    }

    // A tap can be shorter than a frame: it still counts as held for that frame.
    void Put(PadKey key, ButtonControl b) { if (b != null && (b.isPressed || b.wasPressedThisFrame)) held |= key; }
    void Put(PadKey key, bool on) { if (on) held |= key; }

    /// <summary>Takes out the rest position, without a jump where it ends.</summary>
    static Vector2 Round(Vector2 v) { float far = v.magnitude; return far <= Rest ? Vector2.zero : v / far * Mathf.Clamp01((far - Rest) / (Full - Rest)); }

    /// <summary>
    /// A controller nobody has told Unity about, which happens on Linux and in some browsers: a joystick with a lot of buttons. Linux calls
    /// them by name. The others only count them, nearly always in the same order.
    /// </summary>
    sealed class Plain
    {
        static readonly (PadKey Key, string Name, int Place)[] names =
        {
            (PadKey.A, "A", 1), (PadKey.B, "B", 2), (PadKey.X, "X", 3), (PadKey.Y, "Y", 4), (PadKey.Lb, "TriggerLeft", 5), (PadKey.Rb, "TriggerRight", 6), (PadKey.View, "Select", 7), (PadKey.Menu, "Start", 8),
            (PadKey.Lt, "TriggerLeft2", 0), (PadKey.Rt, "TriggerRight2", 0)
        };
        readonly InputDevice of; readonly ButtonControl[] buttons = new ButtonControl[names.Length]; readonly AxisControl x, y, left, right, hatX, hatY; readonly Vector2Control stick, hat; bool known;

        public Plain(InputDevice of)
        {
            this.of = of; var joy = of as Joystick; stick = Find<Vector2Control>("Stick") ?? joy?.stick; hat = Find<Vector2Control>("Hat") ?? joy?.hatswitch;
            for (int i = 0; i < names.Length; i++) buttons[i] = Find<ButtonControl>(names[i].Name) ?? Find<ButtonControl>("Button " + names[i].Place) ?? Find<ButtonControl>("button" + names[i].Place);
            buttons[0] ??= joy?.trigger;
            // Browsers on Linux pass on the order of the kernel: left trigger, right stick, right trigger, cross. With fewer axes there are two sticks and nothing else.
            bool named = Find<AxisControl>("RotateX") != null, many = Find<AxisControl>("Axis 6") != null; AxisControl Axis(string name, string number) => Find<AxisControl>(name) ?? (number == null ? null : Find<AxisControl>("Axis " + number));
            x = Axis("RotateX", many ? "2" : "1"); y = Axis("RotateY", many ? "3" : "2"); if (named || many) { left = Axis("Z", "1"); right = Axis("RotateZ", "4"); } if (many) { hatX = Axis("Hat0X", "5"); hatY = Axis("Hat0Y", "6"); }
        }

        T Find<T>(string name) where T : InputControl => of.TryGetChildControl(name) as T;

        public void Read(Pad pad)
        {
            for (int i = 0; i < names.Length; i++) pad.Put(names[i].Key, buttons[i]);
            if (hat != null) Cross(hat.ReadValue()); else if (hatX != null && hatY != null) Cross(new Vector2(hatX.ReadValue(), -hatY.ReadValue()));
            // These triggers are axes that rest at one end.
            if (left != null) pad.Put(PadKey.Lt, left.ReadValue() > Squeeze); if (right != null) pad.Put(PadKey.Rt, right.ReadValue() > Squeeze);
            // There are odd things that call themselves a joystick. One that has never pressed a button has no say.
            if (!(known |= pad.held != PadKey.None)) return;
            if (stick != null) pad.Stick = Round(stick.ReadUnprocessedValue()); if (x != null && y != null) pad.Look = Round(new Vector2(x.ReadValue(), -y.ReadValue()));
            void Cross(Vector2 v) { pad.Put(PadKey.Up, v.y > .5f); pad.Put(PadKey.Down, v.y < -.5f); pad.Put(PadKey.Left, v.x < -.5f); pad.Put(PadKey.Right, v.x > .5f); }
        }
    }
}
