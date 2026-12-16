using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Traffic;

/// <summary>What the player can switch. Kept in the save under names that start with "set.".</summary>
public sealed class Settings
{
    const string Mark = "set.";
    readonly Save save; readonly Dictionary<string, float> known = new();   // some are asked for in every frame
    public Settings(Save save) { this.save = save; }

    // Sound and music can be switched off without losing how loud they were.
    public bool SoundOn { get => Get("soundon", Sound > .005f ? 1 : 0) > 0; set => Set("soundon", value ? 1 : 0); }
    public float Sound { get => Get("sound", .9f); set => Set("sound", value); }
    public bool MusicOn { get => Get("musicon", Music > .005f ? 1 : 0) > 0; set => Set("musicon", value ? 1 : 0); }
    public float Music { get => Get("music", .7f); set => Set("music", value); }

    /// <summary>No shaking, no wobbling lines, no freeze frames.</summary>
    public bool Calm { get => Get("calm", 0) > 0; set => Set("calm", value ? 1 : 0); }
    /// <summary>No bright flashes.</summary>
    public bool NoFlash { get => Get("noflash", 0) > 0; set => Set("noflash", value ? 1 : 0); }
    /// <summary>Small knocks in the hand, on phones and in a controller.</summary>
    public bool Buzzes { get => Get("buzz", 1) > 0; set => Set("buzz", value ? 1 : 0); }
    public bool ShopFolded { get => Get("folded", 0) > 0; set => Set("folded", value ? 1 : 0); }

    /// <summary>Pictures per second, see Picture.Rates. How many points are drawn, 1 being all. How large the interface is, 1 being normal.</summary>
    public int Rate { get => (int)Get("rate", 0); set => Set("rate", value); }
    public float Sharp { get => Mathf.Clamp(Get("sharp", 1), .25f, 1); set => Set("sharp", value); }
    public float Size { get => Mathf.Clamp(Get("size", 1), .5f, 2); set => Set("size", value); }
    /// <summary>How much of the display is drawn in full screen, from one side to the other, 1 being every point of it.</summary>
    public float Part { get => Mathf.Clamp(Get("part", 1), .2f, 1); set => Set("part", value); }
    /// <summary>The window, for the way back from full screen.</summary>
    public Vector2Int Window { get => new((int)Get("window.w", 0), (int)Get("window.h", 0)); set { Set("window.w", value.x); Set("window.h", value.y); } }

    /// <summary>How large the glove is that takes the place of the mouse pointer, 1 being normal. 0: the arrow of the system stays.</summary>
    public float Pointer { get => Mathf.Clamp(Get("pointer", 1), 0, 2); set => Set("pointer", value); }
    /// <summary>How fast the glove of the controller and the arrow keys moves, 1 being normal.</summary>
    public float Glove { get => Mathf.Clamp(Get("glove", 1), .3f, 2); set => Set("glove", value); }
    /// <summary>How often the buttons of the controller have been explained.</summary>
    public int Told { get => (int)Get("told", 0); set => Set("told", value); }

    public void Apply(App app)
    {
        Traffic.Sound.Volume = SoundOn ? Sound : 0; Traffic.Music.Volume = MusicOn ? Music : 0; app.Street.Calm = Calm; app.Street.NoFlash = NoFlash; app.Street.Glove.Speed = Glove; Buzz.On = Buzzes; Picture.Apply(this);
    }

    /// <summary>The same settings for a new game.</summary>
    public void CopyTo(Save other) { foreach (var (name, value) in save.Extra) if (name.StartsWith(Mark, StringComparison.Ordinal)) other.Extra[name] = value; }

    float Get(string name, float otherwise)
    {
        if (known.TryGetValue(name, out float f)) return f; return known[name] = save.Extra.TryGetValue(Mark + name, out var v) && float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f) ? f : otherwise;
    }

    void Set(string name, float value) { known[name] = value; save.Extra[Mark + name] = value.ToString("0.###", CultureInfo.InvariantCulture); }
}
