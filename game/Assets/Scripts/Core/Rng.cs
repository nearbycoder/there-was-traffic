namespace Traffic;

/// <summary>Small seeded generator (splitmix64). Its whole state is one number, so it fits in the save.</summary>
public sealed class Rng
{
    public ulong State;

    public Rng(ulong seed) { State = seed; }

    public ulong Next()
    {
        State += 0x9E3779B97F4A7C15UL;
        ulong z = State;
        z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
        z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
        return z ^ (z >> 31);
    }

    /// <summary>0 up to but not including 1.</summary>
    public double Unit() => (Next() >> 11) * (1.0 / 9007199254740992.0);

    public double Between(double low, double high) => low + (high - low) * Unit();

    public int Below(int n) => (int)(Unit() * n);

    public bool Chance(double p) => p > 0 && Unit() < p;
}
