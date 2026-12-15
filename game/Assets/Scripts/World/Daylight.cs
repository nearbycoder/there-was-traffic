using UnityEngine;

namespace Traffic;

public enum Season { Spring, Summer, Autumn, Winter }

/// <summary>The time of day. Every new lane makes it later.</summary>
public sealed class Daylight
{
    public struct Mood
    {
        public Color SkyTop, SkyMid, SkyLow, Far, Near, Hills, City, Cloud;
        public float Night, Stars, Aurora, SunX, SunY, Moon;
    }

    static Color C(uint rgb) => Feel.Hex(rgb);

    static readonly Mood[] moods =
    {
        new() { SkyTop = C(0x4fb6f7), SkyMid = C(0x9bdcff), SkyLow = C(0xe2f6ff), Far = C(0xffffff), Near = C(0xffffff), Hills = C(0x9fd9a8), City = C(0xb4ddf2), Cloud = C(0xffffff), SunX = .62f, SunY = .80f },
        new() { SkyTop = C(0x5aa9ec), SkyMid = C(0xb9dcf0), SkyLow = C(0xffe6ae), Far = C(0xfff0d6), Near = C(0xfff8e8), Hills = C(0xc4cf86), City = C(0xe6cfa6), Cloud = C(0xfff4dc), SunX = .66f, SunY = .52f },
        new() { SkyTop = C(0x5d62c4), SkyMid = C(0xf08a86), SkyLow = C(0xffd184), Far = C(0xffd8bc), Near = C(0xffe6d0), Hills = C(0xc77f86), City = C(0xd8808e), Cloud = C(0xffc0a4), Night = .34f, SunX = .70f, SunY = .20f },
        new() { SkyTop = C(0x2d2f85), SkyMid = C(0x8357b4), SkyLow = C(0xff9e8c), Far = C(0xc4a8d8), Near = C(0xd0b8e2), Hills = C(0x6b4b96), City = C(0x7c4f9c), Cloud = C(0xb684c4), Night = .72f, Stars = .35f, Moon = .7f, SunX = .74f, SunY = -.3f },
        new() { SkyTop = C(0x14164a), SkyMid = C(0x35368a), SkyLow = C(0x6c58ae), Far = C(0x8480d0), Near = C(0x9490da), Hills = C(0x3a3585), City = C(0x3f3888), Cloud = C(0x54509c), Night = 1, Stars = .8f, Moon = 1, SunX = .8f, SunY = -.6f },
        new() { SkyTop = C(0x090b2e), SkyMid = C(0x201f62), SkyLow = C(0x473a92), Far = C(0x7672c6), Near = C(0x8a85d4), Hills = C(0x282768), City = C(0x2d2a6e), Cloud = C(0x3d3a80), Night = 1, Stars = 1, Aurora = 1, Moon = 1, SunX = .8f, SunY = -.6f },
        // The morning after, for the ending. Only Dawn leads here.
        new() { SkyTop = C(0x7cb2f0), SkyMid = C(0xffc9b0), SkyLow = C(0xfff0c4), Far = C(0xffeedd), Near = C(0xfff6ea), Hills = C(0xb7c79a), City = C(0xe8c3b4), Cloud = C(0xffe6da), SunX = .0f, SunY = .34f },
    };
    /// <summary>0 to 1: how much of the morning after has arrived, for the ending.</summary>
    public float Dawn;
    Mood now = moods[0];
    public ref readonly Mood Now => ref now;
    public float Night => now.Night;

    static Mood Mix(in Mood a, in Mood b, float k) => new()
    {
        SkyTop = Color.Lerp(a.SkyTop, b.SkyTop, k), SkyMid = Color.Lerp(a.SkyMid, b.SkyMid, k), SkyLow = Color.Lerp(a.SkyLow, b.SkyLow, Mathf.Min(1, k * 1.5f)), Far = Color.Lerp(a.Far, b.Far, k), Near = Color.Lerp(a.Near, b.Near, k), Hills = Color.Lerp(a.Hills, b.Hills, k), City = Color.Lerp(a.City, b.City, k), Cloud = Color.Lerp(a.Cloud, b.Cloud, k),
        Night = Mathf.Lerp(a.Night, b.Night, k), Stars = Mathf.Lerp(a.Stars, b.Stars, Mathf.Min(1, k * 1.6f)), Aurora = Mathf.Lerp(a.Aurora, b.Aurora, Mathf.Min(1, k * 2.5f)), Moon = Mathf.Lerp(a.Moon, b.Moon, Mathf.Min(1, k * 1.6f)), SunX = b.SunX, SunY = Mathf.Lerp(a.SunY, b.SunY, k),
    };

    /// <param name="lanes">how many lanes are open</param>
    public void Step(int lanes, float dt, bool snap = false)
    {
        var to = moods[Mathf.Clamp(lanes - 1, 0, 5)]; if (Dawn > 0) { to = Mix(to, moods[^1], Dawn); now.SunX = 0; }
        float rate = snap ? 1e4f : .9f;
        now.SkyTop = Feel.Ease(now.SkyTop, to.SkyTop, rate, dt); now.SkyMid = Feel.Ease(now.SkyMid, to.SkyMid, rate, dt); now.SkyLow = Feel.Ease(now.SkyLow, to.SkyLow, rate, dt);
        now.Far = Feel.Ease(now.Far, to.Far, rate, dt); now.Near = Feel.Ease(now.Near, to.Near, rate, dt); now.Hills = Feel.Ease(now.Hills, to.Hills, rate, dt); now.City = Feel.Ease(now.City, to.City, rate, dt); now.Cloud = Feel.Ease(now.Cloud, to.Cloud, rate, dt);
        now.Night = Feel.Ease(now.Night, to.Night, rate, dt); now.Stars = Feel.Ease(now.Stars, to.Stars, rate, dt); now.Aurora = Feel.Ease(now.Aurora, to.Aurora, rate, dt); now.Moon = Feel.Ease(now.Moon, to.Moon, rate, dt);
        now.SunX = Feel.Ease(now.SunX, to.SunX, rate, dt); now.SunY = Feel.Ease(now.SunY, to.SunY, rate, dt);
    }
}
