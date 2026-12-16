using System.Collections.Generic;
using UnityEngine;

namespace Traffic;

/// <summary>Every sound of the game. Call Sound.Play("name") from anywhere; unknown names are silent.</summary>
public sealed class Sound : MonoBehaviour
{
    const int Voices = 40;
    static Sound me;

    readonly Dictionary<string, AudioClip> clips = new();
    readonly Dictionary<string, float> last = new();
    readonly Dictionary<string, AudioSource> loops = new();
    readonly Dictionary<string, float> loopGoal = new();
    readonly AudioSource[] voices = new AudioSource[Voices];
    readonly float[] until = new float[Voices], weight = new float[Voices];
    readonly List<(AudioClip Clip, float Volume, float Pitch, float Pan, float At)> early = new();
    float sfx = 1;

#if UNITY_WEBGL && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")] static extern int TrafficHear();
    /// <summary>A browser stays silent until somebody clicks or presses a key. Unity's own clock does not wait for that, so whatever is started before comes in somewhere in the middle, or never.</summary>
    public static bool Allowed => TrafficHear() != 0;
#else
    public static bool Allowed => true;
#endif

    public static void Create()
    {
        if (me) return;
        me = new GameObject("Sound").AddComponent<Sound>(); DontDestroyOnLoad(me.gameObject);
        if (!FindAnyObjectByType<AudioListener>()) me.gameObject.AddComponent<AudioListener>();
        foreach (var c in Resources.LoadAll<AudioClip>("Audio/Sfx")) me.clips[c.name] = c;
        for (int i = 0; i < Voices; i++) { var s = me.gameObject.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; me.voices[i] = s; }
    }

    /// <summary>0 to 1.</summary>
    public static float Volume { get => me ? me.sfx : 1; set { if (me) me.sfx = Mathf.Clamp01(value); } }

    public static bool Has(string name) => me && me.clips.ContainsKey(name);

    // The big moments can be felt as well. Presses and vehicles are felt only under the player's own finger: see Street.
    static readonly Dictionary<string, Buzz.Kind> felt = new()
    {
        ["green"] = Buzz.Kind.Knock, ["buy_1"] = Buzz.Kind.Knock, ["buy_2"] = Buzz.Kind.Knock, ["buy_3"] = Buzz.Kind.Knock, ["claim"] = Buzz.Kind.Knock, ["citation"] = Buzz.Kind.Knock, ["bloom"] = Buzz.Kind.Knock,
        ["node_1"] = Buzz.Kind.Knock, ["node_2"] = Buzz.Kind.Knock, ["node_3"] = Buzz.Kind.Knock, ["node_4"] = Buzz.Kind.Knock, ["node_5"] = Buzz.Kind.Knock, ["icecream_catch"] = Buzz.Kind.Knock,
        ["build"] = Buzz.Kind.Thump, ["press_stomp"] = Buzz.Kind.Thump, ["cheer"] = Buzz.Kind.Thump, ["goback"] = Buzz.Kind.Thump, ["nope"] = Buzz.Kind.Tick,
    };

    /// <param name="gap">seconds that must pass before the same sound may play again</param>
    public static void Play(string name, float volume = 1, float pitch = 1, float pan = 0, float gap = .035f)
    {
        if (Buzz.On && felt.TryGetValue(name, out var knock)) Buzz.Play(knock);
        if (!me || me.sfx <= 0 || volume <= .01f || !me.clips.TryGetValue(name, out var clip)) return;
        float now = Time.unscaledTime;
        if (me.last.TryGetValue(name, out float t) && now - t < gap && now >= t) return;
        me.last[name] = now;
        // The files are balanced against each other already, so the caller's volume only leans on that balance.
        volume = .55f * Mathf.Pow(volume / .55f, .45f); if (Allowed) me.Say(clip, volume, pitch, pan); else me.early.Add((clip, volume, pitch, pan, now));
    }

    void Say(AudioClip clip, float volume, float pitch, float pan)
    {
        // A free voice, or the quietest one that is busy
        int best = -1; float low = volume, now = Time.unscaledTime;
        for (int i = 0; i < Voices; i++) { if (until[i] <= now) { best = i; break; } if (weight[i] < low) { low = weight[i]; best = i; } }
        if (best < 0) return;
        var s = voices[best]; s.Stop(); s.clip = clip; s.volume = Mathf.Clamp01(volume) * sfx; s.pitch = pitch; s.panStereo = Mathf.Clamp(pan, -.7f, .7f); s.Play();
        until[best] = now + clip.length / Mathf.Max(.1f, Mathf.Abs(pitch)); weight[best] = volume;
    }

    /// <summary>One of name_1 .. name_n, never the same twice in a row.</summary>
    public static void Any(string name, int n, float volume = 1, float pitch = 1, float pan = 0, float gap = .035f)
    {
        pick = (pick + 1 + Feel.Rnd(Mathf.Max(1, n - 1))) % n; Play(name + "_" + (pick + 1), volume, pitch, pan, gap);
    }
    static int pick;

    /// <summary>Sets how loud an endless sound should be; it fades there by itself.</summary>
    public static void Loop(string name, float volume)
    {
        if (!me) return;
        if (!me.loops.ContainsKey(name))
        {
            if (volume <= 0 || !me.clips.TryGetValue(name, out var clip)) return;
            var s = me.gameObject.AddComponent<AudioSource>(); s.clip = clip; s.loop = true; s.volume = 0; me.loops[name] = s;
        }
        me.loopGoal[name] = volume;
    }

    void Update()
    {
        // The click that allows everything wants to be heard itself.
        if (early.Count > 0) early.RemoveAll(e => Time.unscaledTime - e.At > .5f); if (!Allowed) return;
        foreach (var e in early) Say(e.Clip, e.Volume, e.Pitch, e.Pan); early.Clear();
        foreach (var (name, s) in loops)
        {
            float goal = loopGoal[name] * sfx; s.volume = Mathf.MoveTowards(s.volume, goal, Time.unscaledDeltaTime * .8f);
            if (s.volume <= 0 && goal <= 0) { if (s.isPlaying) s.Pause(); } else if (!s.isPlaying) s.Play();
        }
    }
}
