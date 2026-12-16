using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>Otto has forgotten something: end this run and visit the Shell.</summary>
public sealed class BackSheet : Sheet
{
    Label what, gets, keeps; VisualElement go, stay, otto;

    // It costs all lettuce and all lanes, so nobody should come across it by accident.
    public override VisualElement First => stay;

    public override void Build()
    {
        var page = Paper("Go back for it", "ic_home", "fr_brown", "paper-small");
        page.Add(Ui.Box("back-top", otto = Ui.Pic("otto", "back-otto"), Ui.Box("back-says", what = Ui.Text("", "back-what")).Frame("fr_her")));
        page.Add(Ui.Box("back-list", Line("ic_patience", gets = Ui.Text("", "back-line")), Line("ic_roadworks", Ui.Text("The street rolls up behind him. All lanes and roadworks start again.", "back-line")), Line("ic_lettuce", keeps = Ui.Text("", "back-line")), Line("ic_heart", Ui.Text("The Shell, flowers, citations and everything you have found stay.", "back-line"))));
        page.Add(Ui.Box("sure-row", stay = Ui.Button("fr_white", "half-btn", () => Board.Close(), Ui.Text("Not yet", "h btn-text")), go = Ui.Button("fr_yellow", "half-btn", Leave, Ui.Text("Go back", "h btn-text"))));
    }

    static VisualElement Line(string icon, Label text) => Ui.Box("back-row", Ui.Pic(icon, "back-icon"), text);

    /// <summary>"for the cake." or "to check the door."</summary>
    static string Errand(string what) => (what.StartsWith("to ") ? "" : "for ") + what + (what[^1] is '.' or '!' or '?' ? "" : ".");

    public override void Refresh()
    {
        Ui.Show(otto, Game.S.Run > 1 ? "otto" : "otto_bare");
        int more = 0; for (int i = 0; i < Content.ItemCount; i++) if (Game.CanClaim(i)) more += Game.ClaimWorth(i); int have = Game.S.Patience + more;
        what.text = Game.CanGoBack ? "He has forgotten something. He is going back " + Errand(Content.ErrandAfter(Game.S.Run).What) : "He has everything he needs. For now. Find something in the Lost & Found first.";
        gets.text = have == 1 ? "<b>1 Patience</b> to spend in the Shell." : $"<b>{have} Patience</b> to spend in the Shell." + (more > 0 ? $" {more} of it from claims that are ready." : "");
        keeps.text = Game.Now.Keep > 0 ? $"He keeps {Num.Percent(Game.Now.Keep)} of the lettuce: {Num.Short(Game.Kept)}." : "The lettuce stays behind.";
        go.SetEnabled(Game.CanGoBack); go.Frame(Game.CanGoBack ? "fr_yellow" : "fr_grey");
    }

    void Leave()
    {
        if (!Game.CanGoBack) return; Board.Close(); Board.Toasts.Clear();
        // Somebody may have opened the settings on the way. They stay where they are, in front of the Shell.
        Board.Street.Show.GoHome(() => { Game.GoBack(); Board.App.Write(); var open = Board.Open as SettingsSheet; Board.Show(new ShellSheet()); if (open != null) Board.Show(open); });
    }
}
