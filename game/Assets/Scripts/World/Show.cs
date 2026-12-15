using System;
using UnityEngine;

namespace Traffic;

/// <summary>The big moments: a lane rolling out, the way home, the iris, and the ending.</summary>
public sealed class Show
{
    enum Act { None, Leaving, Away, Returning }

    readonly Street street;
    readonly Spring[] lanes = new Spring[6];
    readonly float[] delay = new float[6];
    Act act; float t, iris = 99, irisGoal = 99, irisSpeed; Vector2 irisAt; Action then; int beat;
    public readonly Finale Finale;

    public Show(Street street)
    {
        this.street = street; Finale = new Finale(street);
        for (int i = 0; i < 6; i++) lanes[i] = new Spring(street.IsOpen(i) ? 1 : 0);
    }

    /// <summary>True while the player cannot touch the street.</summary>
    public bool Blocking => act != Act.None || Finale.Running;
    public bool OwnsOtto => act is Act.Leaving or Act.Away or Act.Returning || Finale.Running;
    /// <summary>He is on his way home, at home, or on his way back.</summary>
    public bool Scene => act != Act.None;
    public bool HideOtto => act == Act.Away;
    public bool Away => act == Act.Away;
    int mood = -1;
    /// <summary>The evening moves on only when the new lane has been rolled out.</summary>
    public int Lanes(int open) { if (mood < 0) mood = open; if (lanes[Mathf.Clamp(open - 1, 0, 5)].X > .6f || open < mood) mood = open; return mood; }

    public void LaneOpening(int i) { delay[i] = .55f; lanes[i] = new Spring(0); }

    /// <summary>The save says he is at home: the street stays dark until he comes back.</summary>
    public void StartAway() { act = Act.Away; iris = irisGoal = 0; }

    /// <summary>The picture closes around a point, or opens again. For the ending.</summary>
    public void Shut(Vector2 at, float speed) => Close(at, speed);
    public void Open(Vector2 at, float speed) => Reveal(at, speed);
    public bool Dark => iris <= .001f;

    /// <summary>Otto has forgotten something. Runs the scene, then calls back while the screen is dark.</summary>
    public void GoHome(Action whenDark) { if (act != Act.None) return; act = Act.Leaving; t = 0; beat = 0; then = whenDark; }

    /// <summary>He is back. Call after the rules have started the next run.</summary>
    public void Return()
    {
        act = Act.Returning; t = 0; beat = 0; mood = 1; street.Town.Season = Street.SeasonOf(street.Game.S.Run); street.Rides.Clear(street.Game); street.Loot.Clear(); street.Life.Clear(); street.Words.Clear(); street.Sparks.Clear();
        for (int i = 0; i < 6; i++) { lanes[i] = new Spring(street.IsOpen(i) ? 1 : 0); street.Town.Open[i] = lanes[i].X; }
        street.View.Snap(); street.Day.Dawn = 0; street.Day.Step(1, 1, true); street.Otto.Gave = false; street.Rhoda.Got = false;
        street.Otto.Tucked = 1; street.Otto.X = -8 * street.View.Size; irisAt = new Vector2(-3 * street.View.Size, street.View.FreeBottom + street.View.Size); iris = 0; irisGoal = 0;
    }

    void Close(Vector2 at, float speed) { irisAt = at; if (iris > 30) iris = Far(at); irisGoal = 0; irisSpeed = speed; }
    void Reveal(Vector2 at, float speed) { irisAt = at; iris = 0; irisGoal = Far(at) + 1; irisSpeed = speed; }
    float Far(Vector2 at) { var v = street.View; float x = Mathf.Max(at.x - v.Left, v.Right - at.x), y = Mathf.Max(at.y - v.Bottom, v.Top - at.y); return MathF.Sqrt(x * x + y * y); }

    public void Step(float dt)
    {
        var town = street.Town; float s = street.View.Size; var otto = street.Otto; t += dt;
        for (int i = 0; i < 6; i++)
        {
            bool open = street.IsOpen(i) && act != Act.Leaving && act != Act.Away;
            if (delay[i] > 0) { delay[i] -= dt; if (delay[i] <= 0) { Sound.Play("roll", .55f, .85f); Sound.Play("land_3", .6f, .6f); for (int k = -6; k <= 6; k++) street.Sparks.Skid(k * 1.3f, town.Y(i) + .05f, 2, 1.1f); } }
            if (act is not (Act.Leaving or Act.Away)) lanes[i].To(open && delay[i] <= 0 ? 1 : 0, 1.25f, .52f, dt);
            town.Open[i] = Mathf.Max(0, lanes[i].X);
        }

        if (act == Act.Leaving) Leave(dt, otto, s);
        else if (act == Act.Returning) ComeBack(dt, otto, s);
        Finale.Step(dt);

        if (iris != irisGoal)
        {
            // Closing pauses for a moment on his face, as it should.
            float speed = irisSpeed * street.View.Size; iris = Mathf.MoveTowards(iris, irisGoal, speed * Mathf.Clamp(iris * .55f / Mathf.Max(.1f, street.View.Size), .25f, 3.2f) * dt);
        }
        if (act == Act.None && iris >= irisGoal && irisGoal > 1) { iris = irisGoal = 99; }
    }

    void Leave(float dt, Snail otto, float s)
    {
        var (at, size) = street.Home; float home = at.x, y = at.y; otto.Y = y; otto.Size = size;
        if (beat == 0) { beat = 1; otto.X = home; otto.Startle(); Sound.Play("goback", .9f); street.Sparks.Add(new Sparks.Mote { Art = street.Sparks.Exclaim, X = home + 1.0f * s, Y = y + 2.15f * s, VY = .5f, Size = 1.2f * s, Life = .8f, Color = Paint.White, Fx = Fx.Lit, Layer = Layer.Words }); }
        if (t > .75f) otto.Tucked = 1;
        // Off he rolls, and the street rolls up after him
        float go = Mathf.Max(0, t - 1.15f); otto.X = home - 2.6f * go * go * s - .2f * go * s; otto.Roll = go * go * 190 + go * 60;
        if (go > 0 && Feel.Chance(dt * 16)) street.Sparks.Skid(otto.X + .6f * s, y, 1, s, 1);
        if (beat == 1 && t > .95f) { beat = 2; Sound.Play("roll", .7f); }
        for (int i = 5; i >= 1; i--) { float k = Mathf.Clamp01((t - 1.0f - (5 - i) * .10f) / .38f); if (street.IsOpen(i)) lanes[i].X = Mathf.Min(lanes[i].X, 1 - Feel.Smooth(k)); }
        if (beat == 2 && t > 1.75f) { beat = 3; Close(new Vector2(Mathf.Max(otto.X, street.View.FreeLeft + .9f * s), y + .8f * s), 9); }
        if (beat == 3 && iris <= 0) { beat = 4; act = Act.Away; street.Rides.Clear(street.Game); street.Loot.Clear(); street.Life.Clear(); street.Words.Clear(); street.Sparks.Clear(); var f = then; then = null; f?.Invoke(); }
    }

    void ComeBack(float dt, Snail otto, float s)
    {
        var (at, size) = street.Home; float home = at.x, k = Mathf.Clamp01((t - .25f) / 1.0f), e = Feel.Out(k), from = street.View.FreeLeft - 1.4f * s; otto.Y = at.y; otto.Size = size;
        if (beat == 0 && t > .05f) { beat = 1; Reveal(new Vector2(home, otto.Y + .9f * s), 11); Sound.Play("setoff", .9f); Sound.Play("roll", .5f, 1.2f); }
        otto.X = Mathf.Lerp(from, home, e); otto.Roll = (home - otto.X) / (.62f * size) * 57.3f;
        if (beat == 1 && k >= 1) { beat = 2; otto.Tucked = 0; otto.Roll = 0; otto.Jump(.8f); otto.Happy = 1; Sound.Play("pop_2", .6f); street.Sparks.Puff(home, otto.Y + .3f, 5, s); street.Sparks.Confetti(home, otto.Y + s, 14, 5 * s, s); }
        if (t > 1.9f) act = Act.None;
    }

    public void Draw(Ink ink)
    {
        if (iris > 60) return;
        ink.On(Layer.Top); const int n = 56; float r = Mathf.Max(0, iris), far = 90;
        for (int i = 0; i < n; i++)
        {
            float a = i * 6.2831853f / n, b = (i + 1) * 6.2831853f / n + .02f; var u = new Vector2(MathF.Cos(a), MathF.Sin(a)); var v = new Vector2(MathF.Cos(b), MathF.Sin(b));
            ink.Quad(irisAt + u * r, irisAt + u * far, irisAt + v * far, irisAt + v * r, Paint.Ink, Fx.Lit);
        }
    }
}
