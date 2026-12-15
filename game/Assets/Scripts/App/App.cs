using System;
using System.IO;
using UnityEngine;

namespace Traffic;

/// <summary>Starts the game, runs the frame, and keeps the save.</summary>
public sealed class App : MonoBehaviour
{
    const string Key = "there-was-traffic", Spare = "there-was-traffic-spare";
    const float SaveEvery = 8;

    public static App Me { get; private set; }

    public Game Game { get; private set; }
    public Street Street { get; private set; }
    public Hands Hands { get; private set; }
    public Settings Settings { get; private set; }
    public Board Board { get; private set; }
    /// <summary>Vehicles that turned up while the player was away, 0 if none.</summary>
    public int Gathered { get; private set; }
    float sinceSave; bool wiped;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (Me) return;
        Me = new GameObject("App").AddComponent<App>();
    }

    void Awake()
    {
        Me = this; QualitySettings.vSyncCount = 1;
        if (Application.isMobilePlatform && Application.platform != RuntimePlatform.WebGLPlayer) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; Screen.sleepTimeout = SleepTimeout.NeverSleep; }
        Atlas.Load(); Sound.Create(); Music.Create(); Hands = new Hands();
        Begin(Read());
    }

    void Begin(Save save)
    {
        Settings = new Settings(save);
        Game = new Game(save, (ulong)DateTime.UtcNow.Ticks);
        Street = new Street(Game);
        Settings.Apply(this);
        Gathered = Returned(save);
        if (Gathered > 0) Game.Gift(Gathered);
        Board = new Board(this);
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, .1f);
        Hands.Step(Street.View, dt);
        Street.Input(Hands, dt);
        Game.Tick(dt);
        Board.Step(dt);
        Street.Step(dt);
        Street.Draw();
        var end = Street.Show.Finale; if (end.Tune) Music.Only("m_finale", .5f, 9); else if (end.Encore) Music.Street(6, 1); else if (Board.Hud.Overture) Music.Only("m_title", .9f, 9); else if (Board.Open is ShellSheet) Music.Only("m_shell"); else Music.Street(Street.Show.Away || end.Running ? 0 : Street.LanesOpen, Street.Energy);
        sinceSave += dt; if (sinceSave > SaveEvery) Write();
    }

    /// <summary>The web page says how much of the canvas lies under notches and rounded corners: left, top, right and bottom, in pixels.</summary>
    public void Insets(string text)
    {
        var n = text.Split(' '); if (n.Length == 4 && float.TryParse(n[0], out float l) && float.TryParse(n[1], out float t) && float.TryParse(n[2], out float r) && float.TryParse(n[3], out float b)) Board.Insets = new Vector4(l, t, r, b);
    }

    // ---- saving -------------------------------------------------------------------------------

    static Save Read()
    {
        string text = Get(Key); if (text.Length == 0) text = Get(Spare);
        return Save.FromText(text);
    }

    public void Write()
    {
        sinceSave = 0; if (wiped || Game == null) return;
        Game.S.Extra["left"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(System.Globalization.CultureInfo.InvariantCulture);
        string now = Get(Key); if (now.Length > 0) Put(Spare, now);
        Put(Key, Game.S.ToText()); PlayerPrefs.Save();
    }

#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
    // Unity 7's first beta keeps the preferences of every Linux game in the same "unknown/unknown" folder. The progress gets a place of its own, ~/.local/share/there-was-traffic, and the preferences stay the backup.
    static string At(string key) => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.Create), "there-was-traffic", key == Key ? "save.txt" : "save-before.txt");

    static string Get(string key)
    {
        try { if (File.Exists(At(key))) return File.ReadAllText(At(key)); } catch (Exception e) { Debug.LogWarning("The save could not be read: " + e.Message); }
        return PlayerPrefs.GetString(key, "");
    }

    static void Put(string key, string text)
    {
        PlayerPrefs.SetString(key, text);
        try { Directory.CreateDirectory(Path.GetDirectoryName(At(key))); string fresh = At(key) + ".new"; File.WriteAllText(fresh, text); if (File.Exists(At(key))) File.Replace(fresh, At(key), null); else File.Move(fresh, At(key)); }
        catch (Exception e) { Debug.LogWarning("The save could not be written: " + e.Message); }
    }

    static void Drop(string key)
    {
        PlayerPrefs.DeleteKey(key);
        try { File.Delete(At(key)); } catch (Exception e) { Debug.LogWarning("The save could not be removed: " + e.Message); }
    }
#else
    static string Get(string key) => PlayerPrefs.GetString(key, "");
    static void Put(string key, string text) => PlayerPrefs.SetString(key, text);
    static void Drop(string key) => PlayerPrefs.DeleteKey(key);
#endif

    /// <summary>One vehicle for every two and a half minutes away, up to a decent jam.</summary>
    static int Returned(Save s)
    {
        if (!s.Extra.TryGetValue("left", out var t) || !long.TryParse(t, out long left) || s.Opened < 5) return 0;
        double minutes = (DateTimeOffset.UtcNow.ToUnixTimeSeconds() - left) / 60.0; return minutes < 5 ? 0 : (int)Math.Min(24, minutes / 2.5);
    }

    public void StartOver()
    {
        wiped = true; Drop(Key); Drop(Spare); PlayerPrefs.Save(); Me = null;
        UnityEngine.SceneManagement.SceneManager.LoadScene(0); Boot2();
    }

    static void Boot2() { var go = new GameObject("Restart"); DontDestroyOnLoad(go); go.AddComponent<Restart>(); }
    sealed class Restart : MonoBehaviour { void Start() { Me = new GameObject("App").AddComponent<App>(); Destroy(gameObject); } }

    void OnApplicationPause(bool paused) { if (paused) Write(); }
    void OnApplicationFocus(bool focus) { if (!focus) Write(); }
    void OnApplicationQuit() => Write();
}
