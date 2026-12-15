using System;
using UnityEngine;
#if (UNITY_IOS || UNITY_WEBGL) && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Traffic;

/// <summary>Small knocks in the hand, on phones that can do it.</summary>
public static class Buzz
{
    public enum Kind { Tick, Knock, Thump }

    public static bool On = true;
    static float last = -9; static int heavy;

    public static void Play(Kind kind)
    {
        if (!On || !Can) return;
        // A light one never interrupts a heavy one, and they do not run into each other.
        float now = Time.unscaledTime, since = now - last; if (since >= 0 && since < ((int)kind > heavy ? .02f : kind == Kind.Tick ? .075f : .11f)) return;
        last = now; heavy = (int)kind; Knock((int)kind);
    }

#if UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] static extern void TrafficBuzz(int kind);
    public static bool Can => true;
    static void Knock(int kind) => TrafficBuzz(kind);
#elif UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] static extern int TrafficCanBuzz();
    [DllImport("__Internal")] static extern void TrafficBuzz(int kind);
    static int can = -1;
    public static bool Can { get { if (can < 0) can = TrafficCanBuzz(); return can > 0; } }
    static void Knock(int kind) => TrafficBuzz(kind);
#elif UNITY_ANDROID && !UNITY_EDITOR
    // KEYBOARD_TAP, VIRTUAL_KEY and LONG_PRESS of android.view.HapticFeedbackConstants. They need no permission and respect the phone's own switch.
    static readonly int[] feel = { 3, 1, 0 };
    static AndroidJavaObject activity, view; static AndroidJavaRunnable run; static volatile int next; static volatile bool broken;
    public static bool Can => !broken;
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
    public static bool Can => false;
    static void Knock(int kind) { }
#endif
}
