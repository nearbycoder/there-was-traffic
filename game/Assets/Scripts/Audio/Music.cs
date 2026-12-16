using System.Collections.Generic;
using UnityEngine;

namespace Traffic;

/// <summary>
/// The street plays one tune in layers: every lane adds its instrument. All layers run in step, only their loudness changes,
/// so a new lane joins in on the beat. A layer is loaded shortly before it is needed.
/// </summary>
public sealed class Music : MonoBehaviour
{
    static Music me;
    static readonly string[] street = { "m1_bike", "m2_road", "m3_rail", "m4_water", "m5_runway", "m6_stars" };

    sealed class Track
    {
        public AudioSource Source; public float Goal, Level, Speed = .5f, Rate = 1; public double Since; public bool InStep, Asked, On, Held;
        public bool Ready => Source.clip.loadState == AudioDataLoadState.Loaded;
        public void Load() { if (!Asked) { Asked = true; Source.clip.LoadAudioData(); } }
        public void Stop() { Source.Stop(); Source.pitch = Rate = 1; On = Held = false; }
    }
    readonly Dictionary<string, Track> tracks = new();
    float volume = .8f, duck = 1;
    double began;   // when bar one of the street's tune was played, on the sound card's clock
    bool running;

    public static void Create()
    {
        if (me) return;
        me = new GameObject("Music").AddComponent<Music>(); DontDestroyOnLoad(me.gameObject);
        foreach (var c in Resources.LoadAll<AudioClip>("Audio/Music"))
        {
            var s = me.gameObject.AddComponent<AudioSource>(); s.clip = c; s.loop = c.name is not ("m_finale" or "m_title"); s.playOnAwake = false; s.volume = 0; s.priority = 0;
            me.tracks[c.name] = new Track { Source = s, InStep = c.name.StartsWith("m") && char.IsDigit(c.name[1]) || c.name == "m_melody" };
        }
        Load("m_title"); Load("m1_bike"); Load("m_melody");
    }

    /// <summary>False when the music is switched off, or while a browser still waits for the first click before it lets anything be heard.</summary>
    public static bool Heard => me && me.volume > 0 && Sound.Allowed;
    public static float Volume { get => me ? me.volume : 1; set { if (me) me.volume = Mathf.Clamp01(value); } }
    /// <summary>0 to 1: pushes the music down for a moment.</summary>
    public static void Duck(float level) { if (me) me.duck = Mathf.Min(me.duck, level); }
    /// <summary>Gets a piece ready before its moment.</summary>
    public static void Load(string name) { if (me && me.tracks.TryGetValue(name, out var t)) t.Load(); }

    static void Set(string name, float goal, float speed = .5f) { if (me && me.tracks.TryGetValue(name, out var t)) { t.Goal = goal; t.Speed = speed; if (goal > 0) t.Load(); } }

    /// <param name="lanes">lanes open; 0 for silence on the street</param>
    /// <param name="energy">0 calm, 1 everything happening at once: brings in the melody</param>
    public static void Street(int lanes, float energy)
    {
        if (!me) return;
        for (int i = 0; i < 6; i++) Set(street[i], i < lanes ? 1 : 0, .6f);
        if (lanes is > 0 and < 6) Load(street[lanes]);
        Set("m_melody", lanes > 0 ? Mathf.SmoothStep(0, 1, energy) : 0, .5f); Set("m_shell", 0, 1.4f); Set("m_finale", 0, .4f); Set("m_title", 0, .8f);
    }

    /// <summary>Only this piece: m_shell, m_title or m_finale. It starts from its beginning.</summary>
    /// <param name="speed">how fast everything else goes away</param>
    /// <param name="rise">how fast it comes in</param>
    public static void Only(string name, float speed = .9f, float rise = .9f)
    {
        if (!me) return;
        foreach (var (n, t) in me.tracks) { if (n == name) { if (t.Goal <= 0 && (t.Level <= .01f || !t.Source.isPlaying)) t.Stop(); t.Load(); } t.Goal = n == name ? 1 : 0; t.Speed = n == name ? rise : speed; }
    }

    /// <summary>How fast a single piece turns: 1 as it was written, 0 stands still, in between it winds down like a record.</summary>
    public static void Wind(string name, float rate) { if (me && me.tracks.TryGetValue(name, out var t)) t.Rate = Mathf.Clamp01(rate); }
    /// <summary>The second of a single piece that can be heard right now, or -1.</summary>
    public static float At(string name) => me && me.volume > 0 && me.tracks.TryGetValue(name, out var t) && t.On && !t.Held && t.Source.isPlaying ? t.Source.timeSamples / (float)t.Source.clip.frequency : -1;
    public static void Seek(string name, float seconds) { if (me && me.tracks.TryGetValue(name, out var t) && t.On) t.Source.timeSamples = Mathf.Clamp((int)(seconds * t.Source.clip.frequency), 0, t.Source.clip.samples - 1); }

    void Update()
    {
        if (!Sound.Allowed) return; float dt = Time.unscaledDeltaTime; duck = Mathf.MoveTowards(duck, 1, dt * .7f);
        bool wanted = false, heard = false; foreach (var t in tracks.Values) if (t.InStep) { wanted |= t.Goal > 0; heard |= t.Level > 0; }
        if (wanted && !running && tracks.TryGetValue(street[0], out var first) && first.Ready) { running = true; began = AudioSettings.dspTime + .15; }
        if (running && !heard && !wanted) { running = false; foreach (var t in tracks.Values) if (t.InStep) t.Stop(); }
        foreach (var t in tracks.Values)
        {
            if (t.InStep) { if (running && !t.On && t.Asked && t.Ready) Join(t); }
            else if (t.Goal > 0 && !t.On && t.Ready) { t.On = true; t.Source.timeSamples = 0; t.Source.Play(); }
            else if (t.On && t.Goal <= 0 && t.Level <= 0) t.Stop();
            if (t.On && !t.InStep) { bool hold = t.Rate < .06f; if (hold != t.Held) { t.Held = hold; if (hold) t.Source.Pause(); else t.Source.UnPause(); } if (!hold) t.Source.pitch = Mathf.Max(.2f, t.Rate); }
            t.Level = Mathf.MoveTowards(t.Level, t.On ? t.Goal : 0, dt * t.Speed); t.Source.volume = t.Level * t.Level * volume * duck * Mathf.Clamp01(t.Rate * 1.6f);
        }
    }

    // Starts a layer a moment from now at the very bar and beat the others will have reached by then.
    void Join(Track t)
    {
        double now = AudioSettings.dspTime, length = t.Source.clip.samples / (double)t.Source.clip.frequency, at = now + .12, into = at - began; t.On = true; t.Since = now;
        if (into < 0) { at = began; into = 0; }
        // In a browser Unity's clock is not the one the music runs on, and in an hour they drift apart. There the others tell where they are.
        else if (Picture.Web) foreach (var o in tracks.Values) if (o != t && o.InStep && o.On && now - o.Since > .5 && o.Source.timeSamples is > 0 and var has) { into = has / (double)o.Source.clip.frequency + .12; break; }
        t.Source.timeSamples = Mathf.Clamp((int)(into % length * t.Source.clip.frequency + .5), 0, t.Source.clip.samples - 1); t.Source.PlayScheduled(at);
    }
}
