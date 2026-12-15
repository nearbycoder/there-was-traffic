using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Traffic;

/// <summary>The cartoon iris: ink all around a circle that opens on arrival and closes on Otto's face when he leaves.</summary>
sealed class ShellIris : VisualElement
{
    readonly ShellPen pen = new(); Vector2 at; float far, k, seconds; bool opening; Action then;

    public ShellIris() { pickingMode = PickingMode.Ignore; style.position = Position.Absolute; style.left = style.top = 0; generateVisualContent += Draw; this.Visible(false); }

    public void Open(Vector2 at, float far, float seconds) => Start(at, far, seconds, true, null);
    public void Close(Vector2 at, float far, float seconds, Action then) => Start(at, far, seconds, false, then);

    void Start(Vector2 at, float far, float seconds, bool opening, Action then)
    {
        this.at = at; this.far = far; this.seconds = seconds; this.opening = opening; this.then = then; k = 0; this.Visible(true); MarkDirtyRepaint();
    }

    public void Finish() { if (opening) { k = 1; this.Visible(false); } }

    public void Step(float dt)
    {
        if (k >= 1 || seconds <= 0) return; k = Mathf.Min(1, k + dt / seconds); MarkDirtyRepaint(); if (k < 1) return;
        if (opening) this.Visible(false); var f = then; then = null; f?.Invoke();
    }

    /// <summary>Closing waits for a moment on his face, as it should.</summary>
    float Radius => opening ? far * k * k : k < .55f ? Mathf.Lerp(far, 84, Feel.Out(k / .55f)) : k < .78f ? 84 : 84 * (1 - (k - .78f) / .22f);

    void Draw(MeshGenerationContext c) { pen.Ring(at, Mathf.Max(0, Radius), far + 900, Paint.Ink, 72); pen.Hand(c); }
}
