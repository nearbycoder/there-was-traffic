using System.Globalization;
using UnityEngine;

namespace Traffic;

/// <summary>What the player can switch. Kept in the save under names that start with "set.".</summary>
public sealed class Settings
{
    readonly Save save;
    public Settings(Save save) { this.save = save; }

    public float Sound { get => Get("sound", .9f); set => Set("sound", value); }
    public float Music { get => Get("music", .7f); set => Set("music", value); }
    /// <summary>No shaking, no wobbling lines, no freeze frames.</summary>
    public bool Calm { get => Get("calm", 0) > 0; set => Set("calm", value ? 1 : 0); }
    /// <summary>No bright flashes.</summary>
    public bool NoFlash { get => Get("noflash", 0) > 0; set => Set("noflash", value ? 1 : 0); }
    /// <summary>Small knocks in the hand, on phones.</summary>
    public bool Buzzes { get => Get("buzz", 1) > 0; set => Set("buzz", value ? 1 : 0); }
    public bool ShopFolded { get => Get("folded", 0) > 0; set => Set("folded", value ? 1 : 0); }

    public void Apply(App app)
    {
        Traffic.Sound.Volume = Sound; Traffic.Music.Volume = Music; app.Street.Calm = Calm; app.Street.NoFlash = NoFlash; Buzz.On = Buzzes;
    }

    float Get(string name, float otherwise) => save.Extra.TryGetValue("set." + name, out var v) && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : otherwise;
    void Set(string name, float value) => save.Extra["set." + name] = value.ToString("0.###", CultureInfo.InvariantCulture);
}
