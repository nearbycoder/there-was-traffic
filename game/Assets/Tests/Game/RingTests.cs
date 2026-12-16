using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Traffic.Tests;

/// <summary>The way from button to button, with a controller or the arrow keys.</summary>
public sealed class RingTests
{
    static readonly Vector2Int left = Vector2Int.left, right = Vector2Int.right, up = Vector2Int.up, down = Vector2Int.down;
    static Stop At(float x, float y, float w = 100, float h = 40) { var r = new Rect(x, y, w, h); return new Stop { Place = () => r }; }

    [Test]
    public void ThroughAGrid()
    {
        var all = new List<Stop>(); for (int y = 0; y < 3; y++) for (int x = 0; x < 4; x++) all.Add(At(x * 120, y * 60));
        for (int y = 0; y < 3; y++) for (int x = 0; x < 4; x++)
        {
            var on = all[y * 4 + x]; Assert.AreSame(x < 3 ? all[y * 4 + x + 1] : null, Ring.Next(on, all, right)); Assert.AreSame(x > 0 ? all[y * 4 + x - 1] : null, Ring.Next(on, all, left));
            // Up is up on the screen, where y grows downwards.
            Assert.AreSame(y > 0 ? all[y * 4 - 4 + x] : null, Ring.Next(on, all, up)); Assert.AreSame(y < 2 ? all[y * 4 + 4 + x] : null, Ring.Next(on, all, down));
        }
    }

    [Test]
    public void WhatLiesStraightAheadComesFirst()
    {
        var on = At(0, 0); var ahead = At(300, 5); var aside = At(130, 130); Assert.AreSame(ahead, Ring.Next(on, new() { on, aside, ahead }, right)); Assert.AreSame(aside, Ring.Next(on, new() { on, aside, ahead }, down));
    }

    [Test]
    public void CrookedThingsMayOverlapALittle()
    {
        var on = At(0, 0, 60, 60); var next = At(50, 12, 60, 60); Assert.AreSame(next, Ring.Next(on, new() { on, next }, right)); Assert.AreSame(on, Ring.Next(next, new() { on, next }, left));
    }

    [Test]
    public void NothingThere()
    {
        var on = At(0, 0); Assert.IsNull(Ring.Next(on, new() { on, At(200, 0) }, left)); Assert.AreEqual(float.MaxValue, Ring.Far(on.Area, on.Area, right)); Assert.IsNull(Ring.Next(on, new() { on }, down));
    }

    /// <summary>Two buttons below a wide one: from each of them up to it, and down again to one of them.</summary>
    [Test]
    public void FromANarrowRowToAWideOne()
    {
        var wide = At(0, 0, 400, 40); var a = At(0, 60, 190, 40); var b = At(210, 60, 190, 40); var all = new List<Stop> { wide, a, b };
        Assert.AreSame(wide, Ring.Next(a, all, up)); Assert.AreSame(wide, Ring.Next(b, all, up)); Assert.IsNotNull(Ring.Next(wide, all, down)); Assert.AreSame(b, Ring.Next(a, all, right));
    }
}
