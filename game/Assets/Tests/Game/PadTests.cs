using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Layouts;

namespace Traffic.Tests;

/// <summary>Controllers of several makes, none of which has to be plugged in.</summary>
public sealed class PadTests : InputTestFixture
{
    static readonly (PadKey Key, string Path)[] printed =
    {
        (PadKey.A, "buttonSouth"), (PadKey.B, "buttonEast"), (PadKey.X, "buttonWest"), (PadKey.Y, "buttonNorth"), (PadKey.Lb, "leftShoulder"), (PadKey.Rb, "rightShoulder"), (PadKey.Lt, "leftTrigger"), (PadKey.Rt, "rightTrigger"),
        (PadKey.View, "select"), (PadKey.Menu, "start"), (PadKey.Up, "dpad/up"), (PadKey.Down, "dpad/down"), (PadKey.Left, "dpad/left"), (PadKey.Right, "dpad/right")
    };
    Pad pad;

    public override void Setup() { base.Setup(); pad = new Pad(); }

    /// <summary>The next frame, in which nothing happens.</summary>
    void Frame() { InputSystem.Update(); pad.Step(); }

    /// <summary>Goes through all buttons: each has to be itself and nothing else, new in one frame and held in the next.</summary>
    void Try(InputDevice device, params (PadKey Key, string Path, float Down, float Up)[] all)
    {
        Frame();
        foreach (var (key, path, down, up) in all)
        {
            Set(device, path, down); pad.Step(); Assert.AreEqual(key, pad.Fresh((PadKey)~0), path); Assert.IsTrue(pad.Used, path);
            Frame(); Assert.AreEqual(PadKey.None, pad.Fresh((PadKey)~0), path + " in the second frame"); Assert.IsTrue(pad.Holds(key), path + " while it is held");
            Set(device, path, up); pad.Step(); Assert.IsFalse(pad.Holds(key), path + " let go");
        }
    }

    [Test]
    public void EveryButtonHasItsName()
    {
        var device = InputSystem.AddDevice<Gamepad>(); Try(device, System.Array.ConvertAll(printed, p => (p.Key, p.Path, 1f, 0f))); Assert.IsTrue(pad.Here);
    }

    [Test]
    public void WhatIsDownAtTheStartCountsForNothing()
    {
        var device = InputSystem.AddDevice<Gamepad>(); Press(device.buttonSouth); pad.Step(); Assert.IsFalse(pad.Began(PadKey.A)); Assert.IsFalse(pad.Holds(PadKey.A));
        Release(device.buttonSouth); pad.Step(); Press(device.buttonSouth); pad.Step(); Assert.IsTrue(pad.Began(PadKey.A)); Assert.IsTrue(pad.Holds(PadKey.A));
    }

    [Test]
    public void AfterSettlingAButtonHasToBePressedAgain()
    {
        var device = InputSystem.AddDevice<Gamepad>(); Frame(); Press(device.buttonEast); Set(device, "leftStick", new Vector2(1, 0)); pad.Step(); pad.Settle(); Assert.IsFalse(pad.Holds(PadKey.B));
        Frame(); Assert.IsFalse(pad.Holds(PadKey.B)); Assert.IsFalse(pad.Began(PadKey.B)); Assert.AreEqual(Vector2.zero, pad.Stick);
        Release(device.buttonEast); Set(device, "leftStick", Vector2.zero); pad.Step(); Press(device.buttonEast); Set(device, "leftStick", new Vector2(1, 0)); pad.Step(); Assert.IsTrue(pad.Holds(PadKey.B)); Assert.AreEqual(1, pad.Stick.x, .001f);
    }

    [Test]
    public void ASmallLeanIsARestingStick()
    {
        var device = InputSystem.AddDevice<Gamepad>(); Frame();
        foreach (var (raw, tilt) in new[] { (.10f, 0f), (.25f, 0f), (.60f, .5f), (.95f, 1f), (1f, 1f) })
        {
            Set(device, "leftStick", new Vector2(0, raw)); Set(device, "rightStick", new Vector2(-raw, 0)); pad.Step(); Assert.AreEqual(tilt, pad.Stick.y, .01f, "left " + raw); Assert.AreEqual(-tilt, pad.Look.x, .01f, "right " + raw);
        }
        Set(device, "leftStick", new Vector2(.12f, .12f)); Set(device, "rightStick", Vector2.zero); pad.Step(); Assert.AreEqual(Vector2.zero, pad.Stick); Assert.IsFalse(pad.Used);
    }

    /// <summary>An old one, whose stick no longer goes back to the middle.</summary>
    [Test]
    public void AWornStickCountsAgainAfterSettling()
    {
        var device = InputSystem.AddDevice<Gamepad>(); Frame();
        foreach (float rest in new[] { .22f, .26f, .40f })
        {
            Set(device, "leftStick", new Vector2(0, -rest)); pad.Step(); pad.Settle(); Frame(); Set(device, "leftStick", new Vector2(0, -1)); pad.Step(); Assert.AreEqual(-1, pad.Stick.y, .001f, "resting at " + rest);
            // What is still pushed down when a menu opens does not count there.
            pad.Settle(); Frame(); Assert.AreEqual(Vector2.zero, pad.Stick); Set(device, "leftStick", new Vector2(0, -rest)); pad.Step(); Set(device, "leftStick", new Vector2(0, -1)); pad.Step(); Assert.AreEqual(-1, pad.Stick.y, .001f, "after letting go to " + rest);
        }
    }

    [Test]
    public void UnpluggingIsNoticedOnce()
    {
        var device = InputSystem.AddDevice<Gamepad>(); Press(device.buttonSouth); pad.Step(); Assert.IsFalse(pad.Lost);
        InputSystem.RemoveDevice(device); Frame(); Assert.IsTrue(pad.Lost); Assert.IsFalse(pad.Here); Assert.IsFalse(pad.Holds(PadKey.A)); Frame(); Assert.IsFalse(pad.Lost);
    }

    [Test]
    public void TheOneInUseStaysInUse()
    {
        var mine = InputSystem.AddDevice<Gamepad>(); var other = InputSystem.AddDevice<Gamepad>(); Frame(); Press(mine.buttonSouth); pad.Step(); Assert.AreSame(mine, pad.Device); Assert.IsTrue(pad.Holds(PadKey.A));
        // The other one lies on the table. Its stick trembles, and somebody knocks against the table.
        foreach (float lean in new[] { .05f, .22f, .12f, .28f, 0 }) { Set(other, "leftStick", new Vector2(lean, 0)); pad.Step(); Assert.AreSame(mine, pad.Device, "a stick at " + lean); Assert.IsTrue(pad.Holds(PadKey.A)); Assert.AreEqual(Vector2.zero, pad.Stick); }
        Release(mine.buttonSouth); pad.Step();
        // Now somebody takes it: with a button, or with a push of the stick.
        Press(other.buttonWest); pad.Step(); Assert.AreSame(other, pad.Device); Assert.IsTrue(pad.Began(PadKey.X)); Release(other.buttonWest); pad.Step(); Assert.AreSame(other, pad.Device);
        Set(mine, "leftStick", new Vector2(0, .9f)); pad.Step(); Assert.AreSame(mine, pad.Device); Assert.Greater(pad.Stick.y, .9f); Set(mine, "leftStick", Vector2.zero); pad.Step();
        // When the battery of one is empty, the other one is there.
        InputSystem.RemoveDevice(mine); Frame(); Assert.AreSame(other, pad.Device); Assert.IsFalse(pad.Lost);
    }

    // ---- those that Unity does not know -------------------------------------------------------------

    static InputDevice Browser(int axes, int buttons) => InputSystem.AddDevice(new InputDeviceDescription
    {
        interfaceName = "WebGL", deviceClass = "Gamepad", product = $"Nobody's Pad {axes} {buttons}", capabilities = $"{{\"mapping\":\"\",\"numAxes\":{axes},\"numButtons\":{buttons}}}"
    });

    [Test]
    public void ABrowserThatOnlyCounts()
    {
        // The order of the Linux kernel, which Firefox passes on: stick, trigger, stick, trigger, cross.
        var device = Browser(8, 11); Assert.IsInstanceOf<Joystick>(device);
        Try(device, (PadKey.A, "Button 1", 1, 0), (PadKey.B, "Button 2", 1, 0), (PadKey.X, "Button 3", 1, 0), (PadKey.Y, "Button 4", 1, 0), (PadKey.Lb, "Button 5", 1, 0), (PadKey.Rb, "Button 6", 1, 0), (PadKey.View, "Button 7", 1, 0), (PadKey.Menu, "Button 8", 1, 0),
            (PadKey.Lt, "Axis 1", 1, -1), (PadKey.Rt, "Axis 4", 1, -1), (PadKey.Left, "Axis 5", -1, 0), (PadKey.Right, "Axis 5", 1, 0), (PadKey.Up, "Axis 6", -1, 0), (PadKey.Down, "Axis 6", 1, 0));
        Set(device, "Stick", new Vector2(0, 1)); Set(device, "Axis 2", -1f); pad.Step(); Assert.AreEqual(1, pad.Stick.y, .01f); Assert.AreEqual(-1, pad.Look.x, .01f);
    }

    [Test]
    public void ABrowserWithTwoSticksAndNothingElse()
    {
        var device = Browser(4, 12); Try(device, (PadKey.A, "Button 1", 1, 0), (PadKey.Menu, "Button 8", 1, 0)); Set(device, "Axis 1", 1f); pad.Step(); Assert.AreEqual(1, pad.Look.x, .01f); Assert.IsFalse(pad.Holds((PadKey)~0));
    }

    [Test]
    public void AThingThatHasNeverPressedAButtonHasNoSay()
    {
        // Some keyboards and tablets call themselves a joystick, with an axis that rests at its end.
        var device = Browser(2, 4); Frame(); Set(device, "Stick", new Vector2(1, 1)); pad.Step(); Assert.AreEqual(Vector2.zero, pad.Stick); Assert.IsFalse(pad.Used);
    }

    [Test]
    public void LinuxCallsThemByName()
    {
        // What SDL tells about an Xbox controller: type, name, size, place. Axes first, then the cross, then eleven buttons.
        int at = 0; string all = ""; void Add(string one) => all += (all.Length > 0 ? "," : "") + one;
        foreach (int usage in new[] { 1, 2, 3, 4, 5, 6 }) { Add($"{{\"featureType\":1,\"usageHint\":{usage},\"featureSize\":4,\"offset\":{at},\"bit\":0,\"min\":-32768,\"max\":32767}}"); at += 4; }
        foreach (int usage in new[] { 12, 13 }) { Add($"{{\"featureType\":4,\"usageHint\":{usage},\"featureSize\":4,\"offset\":{at},\"bit\":0,\"min\":0,\"max\":0}}"); at += 4; }
        int bit = 0; foreach (int usage in new[] { 14, 15, 16, 17, 19, 20, 23, 24, 25, 26, 27 }) Add($"{{\"featureType\":3,\"usageHint\":{usage},\"featureSize\":4,\"offset\":{at},\"bit\":{bit++},\"min\":0,\"max\":0}}");
        var device = InputSystem.AddDevice(new InputDeviceDescription { interfaceName = "Linux", deviceClass = "Joystick", manufacturer = "Microsoft", product = "Some Controller", capabilities = $"{{\"controls\":[{all}]}}" });
        Try(device, (PadKey.A, "A", 1, 0), (PadKey.B, "B", 1, 0), (PadKey.X, "X", 1, 0), (PadKey.Y, "Y", 1, 0), (PadKey.Lb, "TriggerLeft", 1, 0), (PadKey.Rb, "TriggerRight", 1, 0), (PadKey.View, "Select", 1, 0), (PadKey.Menu, "Start", 1, 0));
    }
}
