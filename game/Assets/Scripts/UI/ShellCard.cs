using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>The card of the chosen node: what it does, what the next level does, what it costs, and the button that grows it. Every line has its own place, so the button never moves.</summary>
sealed class ShellCard
{
    public readonly VisualElement Root;
    readonly ShellMedal medal = new(); readonly VisualElement well, buy, inside, sign; readonly Label name, what, change, line, verb, price;
    Node shown; int level; bool down;

    /// <summary>The button is pressed (true) or let go.</summary>
    public Action<bool> Press;
    /// <summary>So many letters fit into one line of the text, and of the name.</summary>
    public int Letters = 40, Title = 40;
    /// <summary>Narrow: what changes stands beside the button, in two lines. Terse: there is no room for the dry line.</summary>
    public bool Narrow, Terse;

    public ShellCard()
    {
        inside = Ui.Box("sh-buy-in", verb = Ui.Text("Grow", "h sh-buy-text"), sign = Ui.Box("pic sh-buy-sign"), price = Ui.Text("", "h sh-buy-text")); buy = Ui.Box("sh-buy", inside, Ui.Glyph("pad_a", "glyph-go")).Solid();
        well = Ui.Box("sh-well", change = Ui.Text("", "sh-change")).Frame("fr_well");
        Root = Ui.Box("sh-card", Ui.Box("sh-face", medal), name = Ui.Text("", "h sh-name"), what = Ui.Text("", "sh-what"), well, line = Ui.Text("", "sh-line"), buy).Frame("fr_card").Solid();
        buy.RegisterCallback<PointerDownEvent>(e => { buy.CapturePointer(e.pointerId); Push(true); }); buy.RegisterCallback<PointerUpEvent>(e => { buy.ReleasePointer(e.pointerId); Push(false); });
        buy.RegisterCallback<PointerCancelEvent>(e => Push(false)); buy.RegisterCallback<PointerCaptureOutEvent>(e => Push(false));
    }

    /// <summary>As if a finger were on the button, or not.</summary>
    public void Push(bool on) { if (on == down) return; down = on; buy.EnableInClassList("down", on); Press?.Invoke(on); }

    public void Show(Node n, int patience)
    {
        bool full = n.Finished, can = n.CanGrow, other = n != shown, grown = !other && n.Level != level; shown = n; level = n.Level; Rest(false);
        if (other) { medal.Wear(n.Def.Id); Ui.Pop(medal, 1.1f, Feel.Any(-2.5f, 2.5f)); }
        medal.Levels(n.Level, n.Max); if (grown) { medal.Bead(n.Level); Ui.Pop(well, .5f); }
        string step = full ? n.Now : Ui.Change(n.Now, n.Next); change.Say(Narrow ? step.Replace(" <", "\n<") : step);
        name.Say(Even(n.Def.Name, Title)); what.Say(Even(n.Def.What + ".", Letters)); line.Say(Even(n.Def.Line, Letters));
        buy.Frame(full ? "fr_well" : can ? "fr_green" : "fr_grey"); buy.EnableInClassList("can", can); buy.EnableInClassList("full", full); verb.Visible(can); Ui.Show(sign, full ? "ic_check" : "ic_patience");
        price.Say(full ? "All grown" : can ? n.Cost.ToString() : n.Cost - patience + " short");
    }

    /// <summary>Nothing is chosen: a smaller card with a few words.</summary>
    public void Say(string icon, string title, string text) { shown = null; medal.Wear(icon, null, null); medal.Levels(0, 0); name.Say(title); what.Say(Even(text, Letters)); Rest(true); }

    void Rest(bool on) { Root.EnableInClassList("rest", on); well.Visible(!on); line.Visible(!on && !Terse); buy.Visible(!on); }

    /// <summary>The button answers: it has grown something, or it can't.</summary>
    public void Knock() => Ui.Pop(inside, .8f);
    public void Refuse() => Ui.Pop(inside, -.5f, Feel.Any(-2f, 2f));

    /// <summary>Breaks a text into lines of about the same length. That looks better than a long one with a single word below it.</summary>
    public static string Even(string text, int letters)
    {
        int from = 0; var lines = text.ToCharArray();
        for (int rows = (text.Length + letters - 1) / letters; rows > 1; rows--)
        {
            int want = from + (text.Length - from) / rows, a = text.LastIndexOf(' ', want), b = text.IndexOf(' ', want), at = b < 0 || want - a < b - want ? a : b;
            if (at <= from) break; lines[at] = '\n'; from = at + 1;
        }
        return new string(lines);
    }
}
