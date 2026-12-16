using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>
/// One citation on the windscreen: the yellow ticket once it is earned, and until then its carbon copy, which still says what it is for and
/// how far along that is.
/// </summary>
public sealed class TicketSlip
{
    public readonly int Index; public readonly VisualElement Root, Stamp; readonly VisualElement tilt, body, copy, ticket, fill, bar, flag; readonly Label count; readonly double of; double had = -1;

    /// <summary>The yellow ticket is on the glass.</summary>
    public bool Stuck { get; private set; }
    /// <summary>How much of it is done, 0 to 1. Nothing for the ones that happen in one go.</summary>
    public float Share => of > 0 ? Mathf.Clamp01((float)(had / of)) : 0;

    public TicketSlip(int index, Game game, Action<TicketSlip> tap)
    {
        // A long sentence gets the small print.
        Index = index; var d = Content.Citations[index]; bool much = d.For.Length > 44; string what = (much ? "<line-height=85%>" : "") + char.ToUpperInvariant(d.For[0]) + d.For[1..] + ".", print = much ? "ticket-slip-what ticket-slip-long" : "ticket-slip-what"; of = Way(game, d.Id).of; tilt = Ui.Box("ticket-tilt"); Root = Ui.Box("ticket-slip", tilt).Solid();
        copy = Ui.Box("ticket-copy", new LostCanvas("ticket-fill", Carbon), Ui.Text(d.Name, "h ticket-slip-name"), Ui.Box("ticket-slip-words", Ui.Text(what, print), bar = Ui.Box("ticket-bar", Ui.Box("ticket-bar-well", fill = Ui.Box("ticket-bar-fill")), count = Ui.Text("", "h ticket-bar-count"))));
        ticket = Ui.Box("ticket-real", Ui.Box("ticket-under"), Ui.Pic("citation", "ticket-paper"), Ui.Text(d.Name, "h ticket-slip-name"), Ui.Box("ticket-slip-words", Ui.Text(what, print)), Stamp = Ui.Box("ticket-stamp", Ui.Text("+" + Num.Percent(Balance.CitationWorth), "h ticket-stamp-text")), flag = Ui.Pic("fr_flag", "ticket-flag"));
        tilt.Add(body = Ui.Box("ticket-body", copy, ticket)); bar.Visible(of > 0); ticket.Visible(false); flag.Visible(false); Ui.Tap(Root, () => tap(this), null).Sign = null;
    }

    /// <summary>What there is and what it takes. These numbers are the ones in Game.CheckCitations.</summary>
    static (double has, double of) Way(Game g, string id)
    {
        var s = g.S; return id switch
        {
            "c_press1" => (s.Presses + s.Pecks, 100), "c_press2" => (s.Presses + s.Pecks, 1000), "c_press3" => (s.Presses + s.Pecks, 10000), "c_open1" => (s.Opened, 100), "c_open2" => (s.Opened, 2000), "c_back2" => (s.GoneBack, 5),
            "c_book" => (Many(Content.ItemCount, i => s.Finds[i] > 0), Content.ItemCount), "c_paint" => (s.Painted, 50), "c_pigeon" => (g.Now.Pigeons, 4), "c_ice" => (s.Trucks, 10), "c_bloom" => (Many(s.Flowers.Length, i => s.Flowers[i] > 1), 3),
            "c_bouquet" => (Many(s.Flowers.Length, i => s.Flowers[i] > 0), s.Flowers.Length), "c_toll" => (s.FromPressing, 1e9), "c_lettuce" => (s.Best, 1e15), _ => (0, 0)
        };
    }

    static int Many(int of, Func<int, bool> good) { int n = 0; for (int i = 0; i < of; i++) if (good(i)) n++; return n; }

    /// <summary>Takes over how far along it is.</summary>
    public void Refresh(Game game)
    {
        if (Stuck || of <= 0) return; double has = Math.Min(of, Way(game, Content.Citations[Index].Id).has); if (has == had) return; had = has;
        count.Say($"{Num.Short(has)} / {Num.Short(of)}"); Ui.Fill(fill, Share);
    }

    /// <summary>The yellow ticket is there, as it was the last time.</summary>
    public void Stick() { Stuck = true; ticket.Visible(true); copy.Visible(false); Crook(); }

    /// <summary>The yellow ticket comes down onto its copy, and then the stamp comes down onto the ticket.</summary>
    public void Slap(Action landed, Action stamped)
    {
        Stuck = true; ticket.AddToClassList("ticket-up"); Stamp.AddToClassList("ticket-up"); ticket.Visible(true); flag.Visible(true); Root.BringToFront(); void At(long time, Action what) => ticket.schedule.Execute(what).StartingIn(time);
        At(30, () => ticket.RemoveFromClassList("ticket-up")); At(150, () => { copy.Visible(false); Crook(); Ui.Pop(body, -.8f, Feel.Any(-.5f, .5f)); landed(); });
        At(330, () => Stamp.RemoveFromClassList("ticket-up")); At(430, () => { Ui.Pop(body, -.45f, Feel.Any(-.3f, .3f)); stamped(); });
    }

    /// <summary>Nobody ever put a parking ticket on straight.</summary>
    void Crook() => tilt.style.rotate = new Rotate((Feel.Hash(Index * 31 + 7) - .5f) * 5);

    public void Knock(float power, float turn) => Ui.Pop(body, power, turn);

    /// <summary>The copy: the same form on thin blue paper, with bites in its sides where it was torn off.</summary>
    static void Carbon(Painter2D p, Rect r)
    {
        Color line = Feel.Hex(0x5a6bb5), paper = Feel.Hex(0xd3dbf5), strip = Feel.Hex(0xaebcec); r = new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 7); float head = r.height * .27f, bite = Mathf.Min(6, r.height / 20); int n = Mathf.Max(5, Mathf.RoundToInt(r.height / 15));
        Torn(new Vector2(1.5f, 3)); p.fillColor = Feel.Fade(Paint.Ink, .34f); p.Fill(); Torn(Vector2.zero); p.fillColor = paper; p.Fill();
        p.fillColor = strip; p.BeginPath(); p.MoveTo(new(r.x + 3, r.y + 1)); p.LineTo(new(r.xMax - 3, r.y + 1)); p.LineTo(new(r.xMax - 3, r.y + head)); p.LineTo(new(r.x + 3, r.y + head)); p.ClosePath(); p.Fill();
        p.Pen(line, 1.8f); p.Line(new(r.x + 4, r.y + head), new(r.xMax - 4, r.y + head + .6f)); float stub = r.x + Mathf.Min(r.width * .22f, r.height * .5f); for (float y = r.y + 7; y < r.yMax - 4; y += 8.5f) p.Dot(new(stub, y), 1.5f, line);
        // A spiral where the snail is on the real one.
        var at = new Vector2((r.x + stub) / 2 + 1, r.y + head + (r.height - head) * .48f); float big = Mathf.Min(stub - r.x, r.height - head) * .29f; p.Pen(strip, big * .32f); p.BeginPath(); for (int i = 0; i <= 26; i++) { float a = i * .46f, far = big * i / 26; var q = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * far; if (i == 0) p.MoveTo(q); else p.LineTo(q); } p.Stroke();
        Torn(Vector2.zero); p.Pen(line, 2.6f); p.Stroke();
        void Torn(Vector2 off)
        {
            float step = r.height / n; p.BeginPath(); p.MoveTo(r.min + off); p.LineTo(new Vector2(r.xMax, r.y) + off);
            for (int i = 0; i < n; i++) { float y = r.y + i * step; p.LineTo(new Vector2(r.xMax, y + step * .25f) + off); p.QuadraticCurveTo(new Vector2(r.xMax - bite * 1.7f, y + step * .5f) + off, new Vector2(r.xMax, y + step * .75f) + off); }
            p.LineTo(r.max + off); p.LineTo(new Vector2(r.x, r.yMax) + off);
            for (int i = n - 1; i >= 0; i--) { float y = r.y + i * step; p.LineTo(new Vector2(r.x, y + step * .75f) + off); p.QuadraticCurveTo(new Vector2(r.x + bite * 1.7f, y + step * .5f) + off, new Vector2(r.x, y + step * .25f) + off); }
            p.ClosePath();
        }
    }
}
