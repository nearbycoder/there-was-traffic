using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>The interface of the ending: everything else steps aside for black bars, two speech bubbles and the credits.</summary>
public sealed class Curtain
{
    readonly Board board; public readonly VisualElement Root; readonly VisualElement over, under, spot, bubble, roll; readonly Label text;
    VisualElement last, go; bool on, rolling; float age, rolled, said, ripe; string saying = ""; Who who;

    public Curtain(Board board)
    {
        this.board = board;
        Root = Ui.Box("curtain", over = Ui.Box("letterbox"), under = Ui.Box("letterbox"), roll = Ui.Box("roll"), spot = Ui.Box("spot", bubble = Ui.Box("said", text = Ui.Text("", "said-text"))));
        spot.Visible(false); roll.Visible(false); over.style.top = -300; under.style.bottom = -300; board.Resized += Bars; Bars();
        board.Street.Show.Finale.Ended += () => { Roll(false); };
    }

    Finale Finale => board.Street.Show.Finale;
    /// <summary>Height of one black bar.</summary>
    float Bar => board.Height * (board.Tall ? .055f : .075f);
    /// <summary>What the bars cover of the street, or null when there is no ending going on.</summary>
    public Vector4? Cover => on ? new Vector4(0, Bar, 0, Bar) : null;

    /// <summary>The bars wait beyond the edge of the screen, which on a phone is further out than the edge of Root.</summary>
    void Bars() { over.style.height = 300 + (on ? Bar : -board.Edge.y); under.style.height = 300 + (on ? Bar : -board.Edge.w); }

    public void Step(float dt)
    {
        if (Finale.Running != on)
        {
            on = Finale.Running; age = 0; Root.EnableInClassList("on", on); Bars();
            if (on) { board.Close(); board.Toasts.Clear(); } else foreach (var e in Others) { e.Visible(true); e.RemoveFromClassList("aside"); }
        }
        if (!on) return; age += dt;
        foreach (var e in Others) { e.AddToClassList("aside"); if (age > .6f) e.Visible(false); }
        Talk(dt); if (Finale.Rolling != rolling) Roll(Finale.Rolling); if (rolling) Move(dt);
    }

    VisualElement[] Others => new[] { board.Hud.Root, board.Shop.Root, board.Toasts.Root };

    // ---- speech ---------------------------------------------------------------------------------

    void Talk(float dt)
    {
        var now = Finale.Says; string line = now?.Text.Replace(". ", ".\n") ?? "";
        if (line != saying)
        {
            saying = line; said = 0; spot.Visible(line.Length > 0); if (line.Length == 0) return;
            who = now.Value.From; bubble.Frame(who == Who.Otto ? "fr_him" : "fr_her"); spot.EnableInClassList("his", who == Who.Otto); spot.EnableInClassList("hers", who != Who.Otto); Ui.Pop(bubble, 1.5f, who == Who.Otto ? -2 : 2);
        }
        if (line.Length == 0) return;
        int before = (int)(said * 30); said += dt; int shown = Mathf.Min(line.Length, (int)(said * 30)); if (shown > before && shown % 2 == 0 && line[Mathf.Min(line.Length - 1, shown)] != ' ') Sound.Play("type", .22f, who == Who.Otto ? .9f : 1.25f, 0, .05f);
        // The whole line is laid out from the start, so that words do not jump to the next row while it is being said.
        text.Say(shown >= line.Length ? line : line[..shown] + "<alpha=#00>" + line[shown..]);
        var head = (who == Who.Otto ? board.Street.Otto : board.Street.Rhoda).Head; var p = board.ToPanel(head + new Vector2(who == Who.Otto ? -.05f : .05f, .62f)); float wide = bubble.resolvedStyle.width - 8; if (!float.IsNaN(wide)) p.x = who == Who.Otto ? Mathf.Max(p.x, wide) : Mathf.Min(p.x, board.Width - wide); spot.style.left = p.x; spot.style.top = p.y;
    }

    // ---- credits --------------------------------------------------------------------------------

    void Roll(bool start)
    {
        rolling = start; roll.Visible(start); roll.Clear(); rolled = 0; last = go = null; if (!start) return; var s = board.Game.S;
        static string Times(double n, string one, string many) => n == 1 ? one : $"{n:#,0} {many}";
        roll.Add(Ui.Pic("logo", "roll-logo"));
        Sign("fr_sign", "otto", "Otto", "as the one who was late");
        Sign("fr_blue", "rhoda", "Rhoda", "as the other one");
        Sign("fr_brown", "pigeon", "The pigeons", "worked for crumbs. And coffee.");
        Sign("fr_sign", "mole_crew.tea", "The moles", "dug up what you paid for");
        Sign("fr_brown", "mabel.happy", "Mabel", "knew all along");
        Sign("fr_blue", "ic_wait", "The button", "was connected");
        Sign("fr_sign", "ic_hand", "You", $"pressed it {Times(s.Presses, "once", "times")}. It helped.");
        Sign("fr_brown", "taxi", "The traffic", $"{Times(s.Opened, "1 vehicle", "vehicles")}, none of them in a hurry now");
        Sign("fr_blue", "ic_home", "Going back", $"{Times(s.GoneBack, "once", "times")}. The oven was off.");
        Sign("fr_sign", "ic_shell", "No snail was hurried", "in the making of this game");
        Sign("fr_brown", "ic_roadworks", "Built by nearbycoder", "with Unity, at a snail's pace");
        last = Sign("fr_sign", "ic_heart", "Thanks for waiting", "It was worth it, wasn't it?");
    }

    VisualElement Sign(string frame, string icon, string name, string line)
    {
        var e = Ui.Box("roll-sign", Ui.Box("roll-chain roll-a"), Ui.Box("roll-chain roll-b"), Ui.Box("roll-card", Ui.Pic(icon, "roll-icon"), Ui.Box("roll-text", Ui.Text(name, "h roll-name"), Ui.Text(line, "roll-line"))).Frame(frame)); roll.Add(e); return e;
    }

    void Move(float dt)
    {
        float high = board.Height, speed = (board.Tall ? 74 : 86) * (Finale.Holding && board.Open == null ? 5 : 1); if (last == null) return;
        // The last sign stays in the middle of the picture.
        float stop = last.layout.yMin + last.layout.height * .55f + high * .5f - (board.Tall ? high * .02f : 0); if (float.IsNaN(stop)) return;
        rolled = Mathf.Min(stop, rolled + speed * dt); roll.style.translate = new Translate(0, high - rolled);
        if (rolled >= stop && go == null) { go = Ui.Button("fr_yellow", "wide-btn roll-go", Leave, Ui.Text("Carry on", "h btn-text"), Ui.Glyph("pad_a", "glyph-go")); ripe = 0; last.Add(go); Ui.Pop(go, 1.4f); Sound.Play("pop_1", .4f); }
        // Whoever has hurried the credits along is still pressing.
        if (go != null && (ripe += dt) > .6f && board.App.Hands.Ok && board.Open == null && !Finale.CreditsOver) (go.userData as Stop)?.Tap();
        void Leave() { Finale.CreditsOver = true; go.Visible(false); }
    }
}
