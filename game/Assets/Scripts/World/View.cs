using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Traffic;

/// <summary>
/// The flat camera. The crossing stands at x = 0 and the kerb on Otto's side at y = 0. The picture zooms out as lanes are added,
/// while the button and Otto keep their size on the screen.
/// </summary>
public sealed class View
{
    readonly Camera cam;
    Spring zoom;
    float shake, roll, kickX, kickY, stage = 1, middle;
    bool first = true;

    /// <summary>Screen edges covered by the interface, in pixels.</summary>
    public float CoverLeft, CoverRight, CoverTop, CoverBottom;
    public float PixelsPerUnit { get; private set; } = 100;
    /// <summary>Size of the things at the kerb (button, Otto) in street units.</summary>
    public float Size { get; private set; } = 1;
    /// <summary>Edges of the whole picture.</summary>
    public float Left { get; private set; }
    public float Right { get; private set; }
    public float Top { get; private set; }
    public float Bottom { get; private set; }
    /// <summary>Edges of the part that no panel covers, before any close-up.</summary>
    public float FreeLeft { get; private set; }
    public float FreeRight { get; private set; }
    public float FreeTop { get; private set; }
    public float FreeBottom { get; private set; }
    public bool Tall { get; private set; }
    /// <summary>The place beside the crosswalk button is taken: by the round buttons, or by Rhoda.</summary>
    public bool Near, Pair;
    /// <summary>There is no room beside the button, so Mabel sells her flowers across the street.</summary>
    public bool Across => Tall || Near || Pair;
    /// <summary>Middle of the picture and half its size, leaving out all shaking.</summary>
    public Vector2 Eye { get; private set; }
    public Vector2 Half { get; private set; }
    /// <summary>Where the camera looks when there is no close-up.</summary>
    public Vector2 StageEye { get; private set; }
    public Vector2 StageMiddle => new(0, (FreeBottom + FreeTop) / 2);
    /// <summary>Extra zoom for the story moments: 1 is normal, more is closer. Focus is the point to look at.</summary>
    public float Close = 1; public Vector2 Focus; public float FocusWeight;
    public bool Calm;

    public View()
    {
        cam = Camera.main ? Camera.main : new GameObject("Camera").AddComponent<Camera>();
        cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Paint.Ink; cam.nearClipPlane = -50; cam.farClipPlane = 50; cam.allowHDR = false; cam.allowMSAA = false;
        cam.transform.rotation = Quaternion.identity;
        var extra = cam.GetUniversalAdditionalCameraData(); extra.renderPostProcessing = false; extra.renderShadows = false; extra.requiresColorOption = CameraOverrideOption.Off; extra.requiresDepthOption = CameraOverrideOption.Off;
    }

    /// <param name="lanes">height of all lanes together, in units</param>
    public void Step(float lanes, float dt)
    {
        float W = Mathf.Max(64, Screen.width), H = Mathf.Max(64, Screen.height), w = Mathf.Max(48, W - CoverLeft - CoverRight), h = Mathf.Max(48, H - CoverTop - CoverBottom);
        Tall = h > w * 1.05f;
        // Share of the height for the near pavement, and room beyond the last lane for the café.
        float near = Tall ? .285f : .215f, far = Tall ? 4.4f : 3.1f;
        float units = (lanes + far) / (1 - near);
        // At least one whole vehicle must fit on each side of the crossing.
        float narrow = Tall ? 7.4f : 10f; units = Mathf.Max(units, narrow * h / w);
        if (first) { zoom = new Spring(units); first = false; } else zoom.To(units, .75f, .78f, dt);
        units = Mathf.Max(3, zoom.X);

        // The stage: where things stand. Story close-ups move the camera, never the stage.
        Size = Mathf.Min(units / (Tall ? 9.3f : 8.4f), units * w / h / 2 / 3.4f);
        float freeX = middle = CoverLeft + w / 2, bottom = -near * units; stage = h / units;
        FreeBottom = bottom; FreeTop = bottom + units; FreeLeft = -w / 2 / stage; FreeRight = w / 2 / stage;

        StageEye = new Vector2((W / 2 - freeX) / stage, bottom + (H / 2 - CoverBottom) / stage);
        PixelsPerUnit = stage * Close;
        float cx = (W / 2 - freeX) / PixelsPerUnit, cy = bottom + (H / 2 - CoverBottom) / PixelsPerUnit;
        if (FocusWeight > 0) { cx = Mathf.Lerp(cx, Focus.x + (W / 2 - freeX) / PixelsPerUnit, FocusWeight); cy = Mathf.Lerp(cy, Focus.y + (H / 2 - CoverBottom - h / 2) / PixelsPerUnit, FocusWeight); }

        shake = Feel.Ease(shake, 0, 7, dt); kickX = Feel.Ease(kickX, 0, 14, dt); kickY = Feel.Ease(kickY, 0, 14, dt); roll = Feel.Ease(roll, 0, 9, dt);
        float t = Time.unscaledTime * 31, s = Calm ? 0 : shake;
        float ox = (Mathf.PerlinNoise(t, 0) - .5f) * 2 * s + (Calm ? 0 : kickX), oy = (Mathf.PerlinNoise(0, t) - .5f) * 2 * s + (Calm ? 0 : kickY);
        cam.orthographicSize = H / 2 / PixelsPerUnit;
        cam.transform.SetPositionAndRotation(new Vector3(cx + ox * Size, cy + oy * Size, 0), Quaternion.Euler(0, 0, Calm ? 0 : roll));

        float hx = W / 2 / PixelsPerUnit, hy = H / 2 / PixelsPerUnit, m = .25f * Size / Mathf.Max(.2f, Close); Eye = new Vector2(cx, cy); Half = new Vector2(hx, hy);
        Left = cx - hx - m; Right = cx + hx + m; Bottom = cy - hy - m; Top = cy + hy + m;
    }

    /// <summary>How close to go so that a box of this size just fits into the free part of the picture.</summary>
    public float CloseFor(float w, float h) => Mathf.Min((FreeRight - FreeLeft) / w, (FreeTop - FreeBottom) / h);

    public void Shake(float amount) => shake = Mathf.Min(.22f, shake + amount);
    public void Kick(float x, float y) { kickX = Mathf.Clamp(kickX + x, -.2f, .2f); kickY = Mathf.Clamp(kickY + y, -.2f, .2f); }
    public void Roll(float degrees) => roll = Mathf.Clamp(roll + degrees, -1.5f, 1.5f);
    public void Snap() => first = true;

    /// <summary>Where something on the stage is on the screen, in pixels from the left. Close-ups and shaking do not count.</summary>
    public float OnStage(float x) => middle + x * stage;
    public Vector2 ToWorld(Vector2 screen) => cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 0));
    public Vector2 ToScreen(Vector2 world) => cam.WorldToScreenPoint(new Vector3(world.x, world.y, 0));
}
