using System;
using System.Globalization;
using NUnit.Framework;

namespace Traffic.Tests;

public sealed class NumTests
{
    [TestCase(0, "0")]
    [TestCase(.99, "0")]
    [TestCase(7, "7")]
    [TestCase(950, "950")]
    [TestCase(999.9, "999")]
    [TestCase(1000, "1K")]
    [TestCase(1250, "1.25K")]
    [TestCase(1259.9, "1.25K")]
    [TestCase(9999, "9.99K")]
    [TestCase(10000, "10K")]
    [TestCase(34190, "34.1K")]
    [TestCase(999999, "999K")]
    [TestCase(1e6, "1M")]
    [TestCase(34.1e6, "34.1M")]
    [TestCase(7.02e9, "7.02B")]
    [TestCase(1.1e12, "1.1T")]
    [TestCase(12e15, "12Qa")]
    [TestCase(100e15, "100Qa")]
    [TestCase(3.4e18, "3.4Qi")]
    [TestCase(5e21, "5Sx")]
    [TestCase(62e24, "62Sp")]
    [TestCase(789e27, "789Oc")]
    [TestCase(8.25e30, "8.25No")]
    [TestCase(1e33, "1.00e33")]
    [TestCase(-1250, "-1.25K")]
    [TestCase(double.NaN, "0")]
    [TestCase(double.PositiveInfinity, "lots")]
    public void Short(double value, string text) => Assert.AreEqual(text, Num.Short(value));

    [TestCase(0, "0")]
    [TestCase(999, "999")]
    [TestCase(1000, "1,000")]
    [TestCase(1234567.8, "1,234,567")]
    [TestCase(100e15, "100,000,000,000,000,000")]
    [TestCase(-4200, "-4,200")]
    [TestCase(double.NaN, "0")]
    public void Long(double value, string text) => Assert.AreEqual(text, Num.Long(value));

    [Test]
    public void ShortNeverPromisesMoreThanThereIsAndFitsOnASign()
    {
        string[] units = { "", "K", "M", "B", "T", "Qa", "Qi", "Sx", "Sp", "Oc", "No" };
        var dice = new Rng(5);
        for (int i = 0; i < 20000; i++)
        {
            double value = Math.Pow(10, dice.Between(0, 32.9));
            string text = Num.Short(value);
            int letters = 0;
            while (letters < text.Length && char.IsLetter(text[text.Length - 1 - letters])) letters++;
            string unit = text.Substring(text.Length - letters);
            double shown = double.Parse(text.Substring(0, text.Length - letters), CultureInfo.InvariantCulture) * Math.Pow(1000, Array.IndexOf(units, unit));

            Assert.LessOrEqual(text.Length, 6, text);
            Assert.LessOrEqual(shown, value * (1 + 1e-6), text);
            Assert.Greater(shown, value < 10 ? value - 1 : value * .9 - 1, text);
        }
    }

    [Test]
    public void NumbersLookTheSameInEveryCountry()
    {
        var before = CultureInfo.CurrentCulture;
        var odd = (CultureInfo)CultureInfo.InvariantCulture.Clone();
        odd.NumberFormat.NumberDecimalSeparator = ",";
        odd.NumberFormat.NumberGroupSeparator = ".";
        odd.NumberFormat.NegativeSign = "~";
        try
        {
            CultureInfo.CurrentCulture = odd;
            Assert.AreEqual("1.25K", Num.Short(1250));
            Assert.AreEqual("1,250", Num.Long(1250));
            Assert.AreEqual("12.5%", Num.Percent(.125));
            Assert.AreEqual("×1.5", Num.Times(1.5));
        }
        finally { CultureInfo.CurrentCulture = before; }
    }

    [TestCase(0, "0:00")]
    [TestCase(59.9, "0:59")]
    [TestCase(75, "1:15")]
    [TestCase(3600, "1:00:00")]
    [TestCase(4262, "1:11:02")]
    [TestCase(-5, "0:00")]
    public void Time(double seconds, string text) => Assert.AreEqual(text, Num.Time(seconds));

    [TestCase(.02, "2%")]
    [TestCase(1.5, "150%")]
    [TestCase(.255, "25.5%")]
    public void Percent(double share, string text) => Assert.AreEqual(text, Num.Percent(share));

    [TestCase(3, "×3")]
    [TestCase(1.15, "×1.15")]
    [TestCase(400, "×400")]
    public void Times(double factor, string text) => Assert.AreEqual(text, Num.Times(factor));
}
