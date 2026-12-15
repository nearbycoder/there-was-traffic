using System;

namespace Traffic;

public sealed partial class Game
{
    readonly double[] peck = new double[4];
    double sinceHand;

    /// <summary>Steps filled, 0..Now.SignalSize.</summary>
    public int Signal { get; private set; }
    /// <summary>Green Wave charge, 0..1.</summary>
    public double Wave { get; private set; }
    /// <summary>What the wave multiplies a press with right now: 1, 2 or 3.</summary>
    public int WaveLevel => Now.WaveMost >= 3 && Wave >= Balance.WaveThree ? 3 : Now.WaveMost >= 2 && Wave >= Balance.WaveTwo ? 2 : 1;

    /// <summary>
    /// One press. A hand is good for 12 useful presses a second, and for at most 15 in any single second; more return Amount 0.
    /// During the closing scene presses are passed on without doing anything, so the world can walk him across.
    /// </summary>
    public PressInfo Press(PressBy by)
    {
        var info = new PressInfo { By = by };
        if (by == PressBy.Hand)
        {
            Touch();
            if (InShell || tokens < 1) return info;
            tokens -= 1;
            if (Walking) { info.Amount = 1; Pressed?.Invoke(info); return info; }
            S.Presses++;
            sinceHand = 0;
            if (Now.WaveMost > 1) Wave = Math.Min(1, Wave + Balance.WavePerPress);
        }
        else
        {
            if (InShell || Walking) return info;
            info.Pigeon = pecking;
            S.Pecks++;
        }

        int amount = WaveLevel;
        if (rng.Chance(Now.LuckyChance)) { info.Lucky = true; amount *= 2; }
        if (by == PressBy.Hand && rng.Chance(Now.StompChance)) { info.Stomp = true; amount *= Now.StompPower; }
        if (S.PistachioLeft > 0) amount *= 2;
        if (by == PressBy.Hand && Now.CactusPower > 0 && S.Presses % Balance.CactusEvery == 0) amount *= Now.CactusPower;
        info.Amount = amount;

        if (Now.TollPerPress > 0)
        {
            info.Toll = Now.TollPerPress;
            S.FromPressing = Save.Clean(S.FromPressing + info.Toll);
            Earn(info.Toll);
        }

        Signal += amount;
        info.Greens = Signal / Now.SignalSize;
        Signal -= info.Greens * Now.SignalSize;
        info.Green = info.Greens > 0;
        S.Greens += info.Greens;
        Pressed?.Invoke(info);

        for (int i = info.Greens * Now.VehiclesPerGreen; i > 0; i--) { Arrive(justOpened ?? PickLane(), Cause.Green); justOpened = null; }
        ReportStacks();
        return info;
    }

    void StepWave(double dt)
    {
        sinceHand += dt;
        if (sinceHand > Balance.WaveGrace) Wave = Math.Max(0, Wave - dt / Now.WaveFade);
        waveHeld = Now.WaveMost > 1 && Wave >= .999 ? waveHeld + dt : 0;
        if (S.PistachioLeft > 0)
        {
            S.PistachioLeft = Math.Max(0, S.PistachioLeft - dt);
            if (S.PistachioLeft <= 0) Now.PressFactor = 1;
        }
    }

    int pecking;

    void StepPigeons(double dt)
    {
        int pigeons = Now.Pigeons;
        if (pigeons == 0) return;
        double each = (sinceHand > Balance.PeckAfter ? Now.PeckAlone : Now.PeckBeside) / pigeons;
        for (int i = 0; i < pigeons; i++)
        {
            peck[i] += each * dt;
            if (peck[i] < 1) continue;
            peck[i] -= 1;
            pecking = i;
            Press(PressBy.Pigeon);
        }
    }
}
