using System;
using System.Threading.Tasks;

namespace Traffic.Sim;

/// <summary>One whole game by one person, from the first press to the credits.</summary>
public sealed class Play
{
    const double Frame = 1 / 60.0, Crossing = 45;

    public readonly Style Style;
    public readonly int Seed;
    public readonly Game Game;
    public readonly Log Log;
    public bool Done => Log.Credits >= 0;
    /// <summary>Seconds from the credits until every citation and every flower in full bloom is there. Not a number if nobody looked.</summary>
    public double Extra = double.NaN;

    Play(Style style, int seed, bool diary)
    {
        Style = style;
        Seed = seed;
        ulong mix = new Rng((ulong)seed * 7919 + (ulong)style.Name.Length * 104729 + style.Name[0]).Next();
        Game = new Game(new Save(), mix);
        Log = new Log(Game, diary);
    }

    /// <param name="lastRun">Stop after this run instead of at the credits.</param>
    /// <param name="everything">Go on after the credits until nothing is missing.</param>
    public static Play Run(Style style, int seed, double limit = 4 * 3600, bool diary = false, int lastRun = int.MaxValue, bool everything = false)
    {
        var play = new Play(style, seed, diary);
        var game = play.Game;
        var street = new Street(game, style.Slots);
        var person = new Person(style, game, street, play.Log, (ulong)seed * 31 + 17);
        while (game.Clock < limit && game.S.Run <= lastRun)
        {
            game.Tick(Frame);
            street.Tick(Frame);
            person.Tick(Frame);
            if (!game.CanWalk) continue;
            play.Log.Finish(Crossing);
            game.Tick(1);
            game.FinishWalk();
            if (everything) play.Extra = Afterwards.Finish(style, game, street, 3600);
            break;
        }
        return play;
    }

    public static Play[] Many(Style style, int seeds, bool everything = false)
    {
        var plays = new Play[seeds];
        Parallel.For(0, seeds, i => plays[i] = Run(style, 1 + i, everything: everything));
        return plays;
    }
}
