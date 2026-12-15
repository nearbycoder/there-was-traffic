using System;
using System.Globalization;
using System.Text;

namespace Traffic;

/// <summary>Numbers the way the signs show them.</summary>
public static class Num
{
    static readonly string[] Units = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No" };

    /// <summary>950, 1.25K, 34.1M, 7.02B, 1.1T, 12Qa. Three digits, always rounded down: never promise more than there is.</summary>
    public static string Short(double value)
    {
        if (double.IsNaN(value)) return "0";
        if (value < 0) return "-" + Short(-value);
        if (value < 1000) return Math.Floor(value + 1e-9).ToString("0", CultureInfo.InvariantCulture);
        if (value >= 1e33) return double.IsInfinity(value) ? "lots" : value.ToString("0.00e0", CultureInfo.InvariantCulture);

        int unit = 0;
        while (value >= 999.9999999 && unit < Units.Length - 1) { value /= 1000; unit++; }

        int decimals = value < 10 ? 2 : value < 100 ? 1 : 0;
        double scale = decimals == 2 ? 100 : decimals == 1 ? 10 : 1;
        double cut = Math.Floor(value * scale + 1e-6) / scale;
        string format = decimals == 2 ? "0.##" : decimals == 1 ? "0.#" : "0";
        return cut.ToString(format, CultureInfo.InvariantCulture) + Units[unit];
    }

    /// <summary>All digits, with commas: 100,000,000,000,000,000.</summary>
    public static string Long(double value)
    {
        if (double.IsNaN(value)) return "0";
        if (value < 0) return "-" + Long(-value);
        value = Math.Floor(value + 1e-9);
        if (value >= 1e28) return Short(value);

        string digits = ((decimal)value).ToString("0", CultureInfo.InvariantCulture);
        var text = new StringBuilder(digits.Length + digits.Length / 3);
        for (int i = 0; i < digits.Length; i++)
        {
            if (i > 0 && (digits.Length - i) % 3 == 0) text.Append(',');
            text.Append(digits[i]);
        }
        return text.ToString();
    }

    /// <summary>0.25 becomes 25%.</summary>
    public static string Percent(double share) => Math.Round(share * 100, 1).ToString("0.#", CultureInfo.InvariantCulture) + "%";

    /// <summary>1.5 becomes ×1.5.</summary>
    public static string Times(double factor) => "×" + (factor < 100 ? factor.ToString("0.##", CultureInfo.InvariantCulture) : Short(factor));

    /// <summary>75 seconds become 1:15.</summary>
    public static string Time(double seconds)
    {
        int s = (int)Math.Max(0, Math.Min(seconds, 359999));
        return s >= 3600
            ? string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}:{2:00}", s / 3600, s / 60 % 60, s % 60)
            : string.Format(CultureInfo.InvariantCulture, "{0}:{1:00}", s / 60, s % 60);
    }
}
