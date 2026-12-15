using System;
using UnityEngine;

namespace Traffic;

/// <summary>A snail with opinions: eyes that follow you, a shell that swallows your loot, and things he forgot at home.</summary>
public sealed class Snail
{
    readonly Art art;
    readonly Part body, shell, mouth, bow, shut, joy, low;
    readonly Part[] eye = new Part[2], pupil = new Part[2];
    readonly Spot back, face, hand;

    Spring hop = new(0), squash = new(0), bulge = new(0), droop = new(0), tuck = new(0);
    Spring eyeA = new(0), eyeB = new(0);
    Vector2 gaze, want; float time, blink = 2, blinking, stare, crawl, creeping = 1;

    public float X, Y, Size = 1;
    public bool Flip;
    /// <summary>Which trip home he is on: decides what he is wearing. 1 is the first run.</summary>
    public int Run = 1;
    public Vector2 LookAt; public bool Bored;
    public float Happy;
    /// <summary>1 = completely inside the shell.</summary>
    public float Tucked;
    /// <summary>Turn of the whole snail, for rolling away.</summary>
    public float Roll;
    /// <summary>How fast he is crawling, for the ending.</summary>
    public float Crawl;
    public bool Wears = true, Snorkel;
    /// <summary>For the ending: he has given the flowers away, she has got them.</summary>
    public bool Gave, Got;
    public Vector2 Hand => new(X + (Flip ? -1 : 1) * hand.X * Size, Y + hand.Y * Size);

    public Snail(string name)
    {
        var lids = Atlas.Get(name + "_lids"); shut = lids["shut"]; joy = lids["joy"]; low = lids["low"];
        art = Atlas.Get(name); body = art["body"]; shell = art["shell"]; mouth = art["mouth"]; bow = art["bow"];
        for (int i = 0; i < 2; i++) { eye[i] = art["eye" + i]; pupil[i] = art["pupil" + i]; }
        back = art.At("back", -.2f, 1.2f); face = art.At("face", .76f, 1.4f); hand = art.At("hand", 1.02f, .4f);
    }

    /// <summary>How far he reaches behind himself at size 1, with whatever hangs off his tail.</summary>
    public float Back => !Wears || Run < 6 ? 1.22f : Run < 8 ? 1.44f : 1.60f;
    public Vector2 ShellTop => new(X + (Flip ? 1 : -1) * .16f * Size, Y + .95f * Size);
    public Vector2 Head => new(X + (Flip ? -1 : 1) * face.X * Size, Y + (face.Y + hop.X * .2f) * Size);

    public void Jump(float power = 1) { hop.V = Mathf.Max(hop.V, 3.2f * power); squash.V -= 2.4f * power; eyeA.V += Feel.Rnd(-240, 240) * power; eyeB.V += Feel.Rnd(-240, 240) * power; }
    public void Nod() { squash.V += 1.1f; eyeA.V += Feel.Rnd(-70, 70); eyeB.V += Feel.Rnd(-70, 70); }
    /// <summary>Something has just dropped into the shell.</summary>
    public void Gulp(float size) { bulge.V += Mathf.Min(3.2f, 1.4f * size); }
    public void Startle() { eyeA.V += 420; eyeB.V -= 420; squash.V -= 2.2f; stare = .8f; }
    public void Sigh() { droop.V += 3; }
    /// <summary>Crawls in step with something else: stretched out whenever `turns` is a quarter past a whole number.</summary>
    public void Creep(float turns, float strength = 1) { crawl = turns * 6.2832f / 7; Crawl = strength > .02f ? .0001f : 0; creeping = strength; }

    public void Step(float dt, bool calm = false)
    {
        time += dt; crawl += Crawl * dt; Happy = Feel.Ease(Happy, 0, 1.2f, dt);
        hop.To(0, 2.3f, .42f, dt); if (hop.X < 0) { hop.X = 0; if (hop.V < -1) squash.V += -hop.V * .6f; hop.V = 0; }
        squash.To(0, 3.6f, .28f, dt); bulge.To(0, 4.2f, .26f, dt); droop.To(0, 1.2f, .7f, dt); tuck.To(Tucked, 3.2f, .55f, dt);
        // Eyes: the gaze glides, the stalks lag behind it like springs.
        var head = Head; var to = LookAt - head; float d = to.magnitude; want = d > .01f ? to / Mathf.Max(d, 1.6f * Size) : Vector2.zero; if (Flip) want.x = -want.x;
        if (Bored) want = new Vector2(MathF.Sin(time * .5f) * .5f, -.35f + MathF.Sin(time * .31f) * .3f);
        gaze = Vector2.Lerp(gaze, want, 1 - MathF.Exp(-9 * dt));
        eyeA.To(-gaze.x * 13, 2.5f, .30f, dt); eyeB.To(-gaze.x * 15, 2.1f, .28f, dt);
        stare -= dt; blink -= dt; blinking -= dt;
        if (blink < 0) { blinking = .13f; blink = Feel.Chance(.2f) ? .22f : Feel.Rnd(1.6f, 4.8f); }
    }

    public void Draw(Ink ink, float night)
    {
        float breath = MathF.Sin(time * 2.1f) * .012f, sq = Mathf.Clamp(squash.X * .14f, -.16f, .18f), t = Mathf.Clamp(tuck.X, 0, 1.15f), low = Mathf.Max(0, droop.X) * .10f;
        float dir = Flip ? -1 : 1, lift = hop.X * .42f * Size, creep = Crawl > 0 ? MathF.Sin(crawl * 7) * .045f * (Crawl > .001f ? 1 : creeping) : 0;
        ink.Shadow(X, Y, 1.15f * Size * (1 - t * .4f) * (1 - hop.X * .25f), .115f * Size, .24f);
        var root = Pose.At(X, Y + lift, dir * Size * (1 + sq * .6f + creep), Size * (1 - sq + breath - low - creep));
        if (Roll != 0) root = root.Move(-.10f, .72f).Turn(Roll).Move(.10f, -.72f);
        var look = Look.Plain(night); look.Fx = Fx.Boil | Fx.Soft;

        // Body and head slip into the shell when he tucks in.
        float k = 1 - t; bool worn = Wears && k > .6f;
        var skinPose = root.Move(-.16f * t, .10f * t).Scale(Mathf.Max(.02f, 1 - t * .92f), Mathf.Max(.02f, 1 - t * .80f));
        if (k > .04f)
        {
            Drawing.Part(ink, body, skinPose, look);
            if (worn && Run >= 6) Item(ink, "item_mitt", skinPose.Move(-1.06f, .05f), look);
            if (worn && Run >= 8) Item(ink, "item_mints", skinPose.Move(-1.34f, .30f), look);
            Eyes(ink, skinPose, look, k);
            var m = skinPose; if (mouth != null) ink.Draw(mouth, m.Move(mouth.At.x, mouth.At.y).Scale(1 + Happy * .55f, 1 + Happy * 1.1f), Paint.White, look.Fx);
            if (worn && Run >= 2) Drawing.Part(ink, bow, skinPose.Move(0, MathF.Sin(time * 2.1f) * .004f), look);
        }
        // Shell: heavier than the rest, so it lags and bulges.
        float b = Mathf.Clamp(bulge.X * .13f, -.10f, .16f);
        var sh = root.Move(shell.At.x, shell.At.y).Turn(MathF.Sin(time * 1.3f) * .8f + sq * 20).Scale(1 + b, 1 + b * .7f - breath * .5f).Move(-shell.At.x, -shell.At.y);
        Drawing.Part(ink, shell, sh, look);
        if (Got && k > .6f) Item(ink, Run >= 9 ? "item_bouquet_big" : "item_bouquet_small", skinPose.Move(hand.X, hand.Y).Turn(MathF.Sin(time * 1.7f) * 1.5f - sq * 30), look);
        if (worn)
        {
            var top = sh.Move(back.X, back.Y);
            if (Run >= 5) Item(ink, "item_umbrella", top, look);
            if (Run >= 7) Item(ink, "item_cake", top.Move(0, .20f), look);
            if (Run >= 3 && !Gave) Item(ink, Run >= 9 ? "item_bouquet_big" : "item_bouquet_small", skinPose.Move(hand.X, hand.Y).Turn(MathF.Sin(time * 1.7f) * 1.5f - sq * 30), look);
        }
    }

    public static void DrawFlowers(Ink ink, int run, in Pose p) { var look = Look.Plain(); look.Fx |= Fx.Soft; foreach (var q in Atlas.Get(run >= 9 ? "item_bouquet_big" : "item_bouquet_small").Parts) Drawing.Part(ink, q, p, look); }

    void Item(Ink ink, string name, in Pose p, in Look look) { var a = Atlas.Get(name); foreach (var q in a.Parts) Drawing.Part(ink, q, p, look); }

    void Eyes(Ink ink, in Pose skinPose, in Look look, float k)
    {
        float wide = stare > 0 ? 1.10f : 1; bool closed = blinking > 0 && stare <= 0, glad = Happy > .35f && stare <= 0;
        for (int i = 0; i < 2; i++)
        {
            float turn = (i == 0 ? eyeA.X : eyeB.X) * .8f + droop.X * 6;
            var e = eye[i]; var p = skinPose.Move(e.At.x, e.At.y).Turn(turn).Scale(1, Mathf.Lerp(.35f, 1, k));
            ink.Draw(e, p.Scale(wide, wide), look.Tint, look.Fx, look.Flash);
            // The middle of the eyeball, seen from the foot of the stalk
            var ball = p.Move(pupil[i].At.x - e.At.x - .04f, .40f).Scale(wide);
            if (glad || closed) { ink.Draw(glad ? joy : shut, ball, look.Tint, look.Fx); continue; }
            float size = stare > 0 ? .72f : 1 + Happy * .12f;
            ink.Draw(pupil[i], ball.Move(gaze.x * .062f, gaze.y * .066f).Scale(size), Paint.White, Fx.Soft);
            if (Bored) ink.Draw(low, ball, look.Tint, look.Fx);
        }
        bool glasses = Wears && Run >= 4; if (!glasses && !Snorkel) return;
        // Whatever sits on his eyes sways along with them.
        var f = skinPose.Move(face.X, face.Y - .40f).Turn((eyeA.X + eyeB.X) * .4f + droop.X * 6).Move(0, .40f * Mathf.Lerp(.35f, 1, k));
        Item(ink, glasses ? "item_glasses" : "item_snorkel", f, look);
    }
}
