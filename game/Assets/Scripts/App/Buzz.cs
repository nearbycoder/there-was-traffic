using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
#if (UNITY_IOS || UNITY_WEBGL) && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Traffic;

/// <summary>Small knocks in the hand: in the controller while it is in use, otherwise in phones that can do it.</summary>
public static class Buzz
{
    public enum Kind { Tick, Knock, Thump }

    /// <summary>The player wants it. The controller is what he is holding.</summary>
    public static bool On = true, InPad;
    /// <summary>The controller in use, or null.</summary>
    public static Gamepad Pad;
    /// <summary>There is something here that can do it.</summary>
    public static bool Can => Phone || Motors;

    static float last = -9, left; static int heavy;
    // How strong the heavy and the light motor of a controller run, and for how many seconds.
    static readonly (float Deep, float Fine, float Time)[] motors = { (0, .22f, .04f), (.22f, .34f, .09f), (.62f, .45f, .20f) };

    public static void Play(Kind kind)
    {
        if (!On || !(InPad ? Motors : Phone)) return;
        // A light one never interrupts a heavy one, and they do not run into each other.
        float now = Time.unscaledTime, since = now - last; if (since >= 0 && since < ((int)kind > heavy ? .02f : kind == Kind.Tick ? .075f : .11f)) return;
        last = now; heavy = (int)kind; if (!InPad) { Knock((int)kind); return; }
        var (deep, fine, time) = motors[(int)kind]; left = time; Rumble(deep, fine, time);
    }

    /// <summary>The motors of a controller run until they are told to stop.</summary>
    public static void Step() { if (left > 0 && (left -= Time.unscaledDeltaTime) <= 0) Still(); }
    public static void Still() { left = 0; Rumble(0, 0, 0); }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern int TrafficCanRumble();
    [DllImport("__Internal")] static extern void TrafficRumble(float deep, float fine, float seconds);
    static bool Motors => TrafficCanRumble() > 0;
    static void Rumble(float deep, float fine, float time) { if (time > 0) TrafficRumble(deep, fine, time); }
#else
    // On a Mac, Unity reaches the motors of PlayStation controllers only.
    static bool Motors => Pad != null && (Application.platform != RuntimePlatform.OSXPlayer || Pad is DualShockGamepad);
    static Gamepad shaking;
    static void Rumble(float deep, float fine, float time)
    {
        // The one that shakes also gets the order to stop, even if somebody has picked up another one by then.
        if (time > 0 && shaking != Pad) { if (shaking is { added: true }) shaking.SetMotorSpeeds(0, 0); shaking = Pad; }
        if (shaking is { added: true }) shaking.SetMotorSpeeds(deep, fine); if (time <= 0) shaking = null;
    }
#endif

#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
    // Tablets often have no motor.
    static readonly bool motor = SystemInfo.supportsVibration;
#endif

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void TrafficBuzz(int kind);
    static bool Phone => motor;
    static void Knock(int kind) => TrafficBuzz(kind);
#elif UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern int TrafficCanBuzz();
    [DllImport("__Internal")] static extern void TrafficBuzz(int kind);
    static int can = -1;
    static bool Phone { get { if (can < 0) can = TrafficCanBuzz(); return can > 0; } }
    static void Knock(int kind) => TrafficBuzz(kind);
#elif UNITY_ANDROID && !UNITY_EDITOR
    // KEYBOARD_TAP, VIRTUAL_KEY and LONG_PRESS of android.view.HapticFeedbackConstants. They need no permission and respect the phone's own switch.
    static readonly int[] feel = { 3, 1, 0 };
    static AndroidJavaObject activity, view; static AndroidJavaRunnable run; static volatile int next; static volatile bool broken;
    static bool Phone => motor && !broken;
    static void Knock(int kind)
    {
        try
        {
            if (activity == null) { using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); activity = player.GetStatic<AndroidJavaObject>("currentActivity"); run = new AndroidJavaRunnable(Touch); }
            next = feel[kind]; activity.Call("runOnUiThread", run);
        }
        catch (Exception) { broken = true; }
    }
    static void Touch()
    {
        try { view ??= activity.Call<AndroidJavaObject>("getWindow").Call<AndroidJavaObject>("getDecorView"); view.Call<bool>("performHapticFeedback", next); }
        catch (Exception) { broken = true; }
    }
#else
    static bool Phone => false;
    static void Knock(int kind) { }
#endif
}
