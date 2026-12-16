using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Traffic.Tests;

/// <summary>Mouse, finger, keyboard and controller on one table.</summary>
public sealed class HandsTests : InputTestFixture
{
    Hands hands; View view; Gamepad pad; Keyboard keys; Mouse mouse; Touchscreen glass;

    public override void Setup() { base.Setup(); keys = InputSystem.AddDevice<Keyboard>(); mouse = InputSystem.AddDevice<Mouse>(); pad = InputSystem.AddDevice<Gamepad>(); glass = InputSystem.AddDevice<Touchscreen>(); view = new View(); hands = new Hands { Focus = () => true }; Step(); Step(); }

    public override void TearDown() { foreach (var camera in Object.FindObjectsByType<Camera>(FindObjectsSortMode.None)) Object.DestroyImmediate(camera.gameObject); base.TearDown(); }

    void Step() => hands.Step(view, 1 / 60f);
    void Frame() { InputSystem.Update(); Step(); }
    void Point(float x, float y) { Move(mouse.position, new Vector2(x, y), new Vector2(20, 0)); Step(); }
    /// <summary>Whether the glove and the arrow of the system show where the mouse is.</summary>
    (bool Glove, bool Arrow) Who(float size = 1) => MouseGlove.Who(hands, size);

    [Test]
    public void TheGameFollowsWhateverIsUsed()
    {
        Move(mouse.position, new Vector2(100, 100), new Vector2(100, 100)); Step(); Assert.AreEqual(Grip.Mouse, hands.Grip);
        Press(pad.buttonSouth); Step(); Assert.AreEqual(Grip.Pad, hands.Grip); Assert.IsTrue(hands.Steers); Assert.IsTrue(hands.KeyBegan); Release(pad.buttonSouth); Step();
        // It buzzes, and the mouse beside it moves a little.
        Move(mouse.position, new Vector2(101, 100), new Vector2(1, 0)); Step(); Assert.AreEqual(Grip.Pad, hands.Grip, "a nudge");
        Move(mouse.position, new Vector2(160, 100), new Vector2(59, 0)); Step(); Assert.AreEqual(Grip.Mouse, hands.Grip, "somebody takes the mouse");
        Press(keys.leftArrowKey); Step(); Assert.AreEqual(Grip.Keys, hands.Grip); Assert.AreEqual(-1, hands.Stick.x, .001f); Release(keys.leftArrowKey); Step();
        BeginTouch(1, new Vector2(50, 50)); Step(); Assert.AreEqual(Grip.Touch, hands.Grip); EndTouch(1, new Vector2(50, 50)); Step(); Assert.AreEqual(Grip.Touch, hands.Grip, "it stays until something else is used");
        Set(pad, "leftStick", new Vector2(0, -1)); Step(); Assert.AreEqual(Grip.Pad, hands.Grip);
    }

    [Test]
    public void WithoutItsControllerTheGameGoesBackToTheMouse()
    {
        Press(pad.buttonSouth); Step(); InputSystem.RemoveDevice(pad); Frame(); Assert.AreEqual(Grip.Mouse, hands.Grip); Assert.IsFalse(hands.KeyHeld);
    }

    [Test]
    public void ALetterPressesTheButtonButNotInAMenu()
    {
        Press(keys.gKey); Step(); Assert.IsTrue(hands.KeyBegan); Assert.IsTrue(hands.KeyHeld); Assert.IsFalse(hands.Ok); Assert.IsFalse(hands.OkHeld); Release(keys.gKey); Step();
        Press(keys.spaceKey); Step(); Assert.IsTrue(hands.KeyBegan); Assert.IsTrue(hands.Ok);
    }

    [Test]
    public void WhoeverLearnsWithTheKeysAloneGetsToSeeTheKeys()
    {
        Move(mouse.position, new Vector2(100, 100), new Vector2(100, 100)); Step(); Space(); Assert.AreEqual(Grip.Mouse, hands.Grip, "the lesson is over");
        hands.Learning = true; Space(); Assert.AreEqual(Grip.Mouse, hands.Grip, "the mouse has just been used"); for (int i = 0; i < 260; i++) Frame(); Assert.AreEqual(Grip.Mouse, hands.Grip, "nothing was pressed"); Space(); Assert.AreEqual(Grip.Keys, hands.Grip);
        Move(mouse.position, new Vector2(160, 100), new Vector2(60, 0)); Step(); Assert.AreEqual(Grip.Mouse, hands.Grip); Space(); Assert.AreEqual(Grip.Mouse, hands.Grip);

        void Space() { Press(keys.spaceKey); Step(); Release(keys.spaceKey); Step(); }
    }

    [Test]
    public void AShortcutIsNotForUs()
    {
        Move(mouse.position, new Vector2(100, 100), new Vector2(100, 100)); Step();
        foreach (var with in new[] { keys.leftCtrlKey, keys.rightCtrlKey, keys.leftMetaKey, keys.rightMetaKey, keys.leftAltKey, keys.rightAltKey })
        {
            Press(with); Press(keys.rKey); Step(); Assert.IsFalse(hands.KeyBegan); Assert.IsFalse(hands.KeyHeld); Release(keys.rKey); Step();
            Press(keys.digit2Key); Step(); Assert.AreEqual(0, hands.Digit, with.name); Release(keys.digit2Key); Step(); Press(keys.leftArrowKey); Step(); Assert.AreEqual(Vector2.zero, hands.Stick, with.name); Assert.AreEqual(Grip.Mouse, hands.Grip, with.name); Release(keys.leftArrowKey); Release(with); Step();
        }
        Press(keys.digit2Key); Step(); Assert.AreEqual(2, hands.Digit); Release(keys.digit2Key); Step();
    }

    /// <summary>It lies beside the keyboard, is only charging, and has seen better days.</summary>
    [Test]
    public void AWornStickDoesNotBeatTheArrowKeys()
    {
        Set(pad, "leftStick", new Vector2(.32f, 0)); Step(); Press(keys.leftArrowKey); Step(); Assert.AreEqual(new Vector2(-1, 0), hands.Stick); Assert.AreEqual(Grip.Keys, hands.Grip); Frame(); Assert.AreEqual(new Vector2(-1, 0), hands.Stick);
    }

    [Test]
    public void TheCrossAndShiftWithAnArrowOpenMenus()
    {
        Press(pad.dpad.up); Step(); Assert.AreEqual(PadKey.Up, hands.Cross); Assert.AreEqual(Vector2.zero, hands.Stick); Frame(); Assert.AreEqual(PadKey.None, hands.Cross); Release(pad.dpad.up); Step();
        Press(keys.leftShiftKey); Press(keys.rightArrowKey); Step(); Assert.AreEqual(PadKey.Right, hands.Cross); Assert.AreEqual(Vector2.zero, hands.Stick, "the glove stays where it is");
    }

    [Test]
    public void OneStepAtATimeInAMenu()
    {
        Set(pad, "leftStick", new Vector2(.8f, .5f)); Step(); Assert.AreEqual(Vector2Int.right, hands.Way); Assert.IsTrue(hands.Fresh); Frame(); Assert.AreEqual(Vector2Int.zero, hands.Way, "not again at once");
        Set(pad, "leftStick", new Vector2(.62f, .70f)); Step(); Assert.AreEqual(Vector2Int.zero, hands.Way, "nearly the same direction"); Set(pad, "leftStick", new Vector2(.2f, .95f)); Step(); Assert.AreEqual(Vector2Int.up, hands.Way);
    }

    [Test]
    public void ANewMenuWaitsForAllFingersToComeUp()
    {
        Press(pad.buttonSouth); Press(keys.spaceKey); Step(); hands.Settle(); Assert.IsFalse(hands.Ok); Frame(); Assert.IsFalse(hands.OkHeld); Assert.IsFalse(hands.KeyHeld);
        Release(pad.buttonSouth); Release(keys.spaceKey); Step(); Press(pad.buttonSouth); Step(); Assert.IsTrue(hands.Ok); Assert.IsTrue(hands.OkHeld);
    }

    [Test]
    public void WhoeverHammersOnTheButtonDoesNotAnswerAMenu()
    {
        Hammer(4); hands.Open(); Hammer(6, () => { Assert.IsFalse(hands.Ok); Assert.IsFalse(hands.OkHeld); });
        for (int i = 0; i < 26; i++) Frame(); Press(pad.buttonSouth); Step(); Assert.IsTrue(hands.Ok, "after a moment of rest"); Assert.IsTrue(hands.OkHeld); Release(pad.buttonSouth); Step();
        // Nobody else has to wait.
        for (int i = 0; i < 60; i++) Frame(); hands.Open(); Frame(); Press(keys.enterKey); Step(); Assert.IsTrue(hands.Ok); Release(keys.enterKey); Step();
        // Back on the street it goes on at once.
        Hammer(2); hands.Open(); hands.Settle(); Press(pad.buttonSouth); Step(); Assert.IsTrue(hands.KeyBegan);

        void Hammer(int times, System.Action then = null) { for (int i = 0; i < times; i++) { Press(pad.buttonSouth); Step(); then?.Invoke(); Frame(); Frame(); Release(pad.buttonSouth); Step(); for (int j = 0; j < 4; j++) { Frame(); then?.Invoke(); } } }
    }

    [Test]
    public void SpaceInOneHandAndTheMouseInTheOther()
    {
        Move(mouse.position, new Vector2(100, 100), new Vector2(100, 100)); Step(); Press(keys.spaceKey); Step(); for (int i = 0; i < 20; i++) Frame(); Assert.IsTrue(hands.KeyHeld);
        // The menu listens to the mouse at once, and afterwards the game goes on as if nothing had happened.
        hands.Open(); Assert.IsFalse(hands.Hammering); Frame(); hands.Settle(); Frame(); Assert.IsTrue(hands.KeyHeld); Release(keys.spaceKey); Step();
        // With the keys alone it is the other way round.
        Press(keys.leftArrowKey); Step(); Release(keys.leftArrowKey); Step(); Press(keys.spaceKey); Step(); hands.Open(); Assert.IsTrue(hands.Hammering); hands.Settle(); Frame(); Assert.IsFalse(hands.KeyHeld);
    }

    [Test]
    public void AStickThatLeansDoesNotKeepTheOthersAway()
    {
        Set(pad, "leftStick", new Vector2(.7f, 0)); Step(); Assert.AreEqual(Grip.Pad, hands.Grip); Assert.Greater(hands.Stick.x, .5f);
        Move(mouse.position, new Vector2(200, 100), new Vector2(200, 100)); Step(); Assert.AreEqual(Grip.Mouse, hands.Grip); for (int i = 0; i < 9; i++) { Set(pad, "leftStick", new Vector2(.66f + .01f * i, .02f * i)); Step(); Assert.AreEqual(Grip.Mouse, hands.Grip); Assert.AreEqual(Vector2.zero, hands.Stick); }
        // The arrow keys move the glove, not the thing on the sofa.
        Press(keys.downArrowKey); Step(); Assert.AreEqual(Grip.Keys, hands.Grip); Assert.AreEqual(new Vector2(0, -1), hands.Stick); Release(keys.downArrowKey); Step();
        Set(pad, "leftStick", new Vector2(0, .9f)); Step(); Assert.AreEqual(Grip.Pad, hands.Grip, "somebody takes it again"); Assert.Greater(hands.Stick.y, .9f);
        BeginTouch(1, new Vector2(50, 50)); Step(); Assert.AreEqual(Grip.Touch, hands.Grip, "a tap counts more than a stick that is held"); Frame(); Assert.AreEqual(Grip.Touch, hands.Grip); EndTouch(1, new Vector2(50, 50)); Step(); Assert.AreEqual(Grip.Touch, hands.Grip);
        Press(pad.buttonSouth); Step(); Assert.AreEqual(Grip.Pad, hands.Grip);
    }

    [Test]
    public void TheFirstClickOfAHiddenMouseOnlyBringsItBack()
    {
        Press(pad.buttonSouth); Step(); Release(pad.buttonSouth); Step(); Assert.AreEqual((false, false), Who()); Press(mouse.leftButton); Step(); Assert.AreEqual(Grip.Mouse, hands.Grip); Assert.IsTrue(hands.All[0].Began); Assert.IsTrue(hands.All[0].OnUi); Assert.AreNotEqual((false, false), Who()); Release(mouse.leftButton); Step(); Frame();
        Press(mouse.leftButton); Step(); Assert.IsTrue(hands.All[0].Began); Assert.IsFalse(hands.All[0].OnUi);
    }

    /// <summary>Wherever the mouse is and whatever else is in use: never two of them, and only none while nobody uses a pointer.</summary>
    [Test]
    public void ThereIsAlwaysOnePointer()
    {
        float w = Screen.width, h = Screen.height; Assert.AreEqual((false, true), Who(), "nobody knows yet where it is"); Point(100, 100); Assert.AreEqual((true, false), Who()); Assert.AreEqual((false, true), Who(0), "somebody prefers the arrow");
        foreach (var (x, y) in new[] { (-2f, 100f), (100f, -2f), (w + 2, 100f), (100f, h + 2) }) { Point(x, y); Assert.AreEqual((false, true), Who(), $"outside, at {x} {y}"); }
        foreach (var (x, y) in new[] { (0f, 100f), (100f, 0f), (w, 100f), (100f, h), (w, h) }) { Point(x, y); Assert.AreEqual((true, false), Who(), $"on the edge, at {x} {y}"); }
        hands.Focus = () => false; Step(); Assert.AreEqual((false, true), Who(), "another window is in front"); hands.Focus = () => true; Step(); Assert.AreEqual((true, false), Who());
        Press(pad.buttonSouth); Step(); Release(pad.buttonSouth); Step(); Assert.AreEqual((false, false), Who(), "the controller has a glove of its own"); Assert.AreEqual((false, false), Who(0));
        Point(200, 100); Assert.AreEqual((true, false), Who()); Press(keys.leftArrowKey); Step(); Release(keys.leftArrowKey); Step(); Assert.AreEqual((false, false), Who());
        BeginTouch(1, new Vector2(50, 50)); Step(); EndTouch(1, new Vector2(50, 50)); Step(); Assert.AreEqual((false, true), Who(), "a finger needs no glove"); Point(260, 100); Assert.AreEqual((true, false), Who());
    }

    [Test]
    public void TheGloveGoesOnFromWhereTheMouseWas()
    {
        Point(100, 100); Assert.IsNull(hands.Handed); Press(keys.leftArrowKey); Step(); Assert.AreEqual(view.ToWorld(new Vector2(100, 100)), hands.Handed); Step(); Assert.IsNull(hands.Handed, "only once"); Release(keys.leftArrowKey); Step();
        Press(pad.buttonSouth); Step(); Assert.IsNull(hands.Handed, "from the keys to the controller"); Release(pad.buttonSouth); Step(); Point(-40, 100); Press(pad.buttonSouth); Step(); Assert.IsNull(hands.Handed, "the mouse was not in the picture"); Release(pad.buttonSouth); Step();
    }

    [Test]
    public void ANewGameBeginsWithWhatThePlayerHasInHisHands()
    {
        hands = new Hands(Grip.Pad); Assert.IsTrue(hands.Steers); Assert.AreEqual((false, false), Who()); Step(); Step(); Assert.AreEqual(Grip.Pad, hands.Grip); hands = new Hands(); Assert.AreEqual(Grip.Mouse, hands.Grip); Assert.AreEqual((false, true), Who());
    }

    [Test]
    public void AThumbThatHammersDoesNotHitAMenuEither()
    {
        // The other hand opens a menu in the meantime.
        Tap(() => hands.Pressed()); hands.Open(); Assert.IsTrue(hands.Hammering);
        for (int i = 0; i < 8; i++) { for (int j = 0; j < 10; j++) Frame(); Tap(null); Assert.IsTrue(hands.Hammering, "tap " + i); }
        for (int i = 0; i < 26; i++) Frame(); Assert.IsFalse(hands.Hammering, "after a moment of rest");
        // A menu that is opened in peace listens at once, and a tap in it changes nothing.
        for (int i = 0; i < 60; i++) Frame(); Tap(null); hands.Open(); Assert.IsFalse(hands.Hammering); Tap(null); Assert.IsFalse(hands.Hammering);

        void Tap(System.Action then) { BeginTouch(1, new Vector2(50, 50)); Step(); then?.Invoke(); Frame(); EndTouch(1, new Vector2(50, 50)); Step(); }
    }
}
