using UnityEngine;
using UnityEngine.UIElements;
using Cursor = UnityEngine.Cursor;

namespace Traffic;

/// <summary>
/// Takes the place of the mouse pointer: the glove that the controller moves, large enough to be found at once. Over the street it is open and closes around whatever it
/// picks up, and it points at what wants to be pressed. The arrow of the system is there wherever the glove is not, so there is always exactly one of them.
/// </summary>
public sealed class MouseGlove : VisualElement
{
    enum Pose { Open, Grab, Point }
    const float Unit = 100;                  // interface units for one unit of the drawing, before it is scaled
    const float Near = 62, Shut = .15f;      // how large that unit becomes in front of the interface; how long the glove stays closed around something
    const float Rest = 2.6f;                 // in a scene it makes room after so many seconds without a move

    readonly Board board; readonly VisualElement hand = Ui.Box("mouse-hand"); readonly VisualElement[] poses = new VisualElement[3], shades = new VisualElement[3]; readonly Vector2 tip;
    Pose pose = Pose.Open; Spring lean, press; Vector2 at, hold; float shut, still, wide, doubt; bool known, shy;

    /// <summary>The glove is in the picture, and the arrow of the system is not.</summary>
    public bool Here { get; private set; }

    public MouseGlove(Board board)
    {
        this.board = board; pickingMode = PickingMode.Ignore; this.Css("mouse-glove"); usageHints = hand.usageHints = UsageHints.DynamicTransform; Add(hand);
        var art = Atlas.Get("glove"); var spot = art.At("tip"); tip = new(spot.X, spot.Y - .05f);   // a little inside the finger
        for (int i = 0; i < 3; i++) shades[i] = Picture(i, "mouse-shade", .065f); for (int i = 0; i < 3; i++) poses[i] = Picture(i, "mouse-pose", 0); Take(pose); this.Visible(false);

        VisualElement Picture(int i, string css, float low)
        {
            string name = (Pose)i switch { Pose.Open => "open", Pose.Grab => "grab", _ => "point" }; var e = Ui.Pic("glove." + name, css); hand.Add(e); if (art[name] is not { } part) return e;
            e.style.left = (part.Left + low * .7f) * Unit; e.style.top = (low - part.Top) * Unit; e.style.width = part.W * Unit; e.style.height = part.H * Unit; return e;
        }
    }

    Hands Hands => board.App.Hands;
    Street Street => board.Street;

    /// <summary>Who should show where the mouse is: the glove, the arrow of the system, or nobody, because the player steers with something else.</summary>
    public static (bool Glove, bool Arrow) Who(Hands hands, float size) { bool glove = size > 0 && hands.Over; return (glove, !glove && !hands.Steers); }

    /// <summary>In every frame, after everything that could have moved.</summary>
    public void Step(float dt)
    {
        var mouse = Hands.All[0]; float size = board.App.Settings.Pointer; var (glove, arrow) = Who(Hands, size);
        // An arrow that does not let itself be hidden stays the pointer. Every click tries again.
        if (shy && (mouse.Began || !Arrow.Stays)) shy = false; if (glove && shy) (glove, arrow) = (false, true); if (Cursor.visible != arrow) Cursor.visible = arrow;
        // The system has the last word. If it has brought its arrow back without a reason, it has to be asked anew: to hide what is hidden already does nothing.
        bool here = glove && !Arrow.Stays; doubt = glove && !here && !mouse.Down ? doubt + dt : 0; if (doubt > .3f) { doubt = 0; shy = !Arrow.Goes; Cursor.visible = true; Cursor.visible = false; }
        if (here != Here) { Here = here; this.Visible(here); known = false; }
        // Over the street it is as large as the one of the controller, but never too small to be found.
        float far = board.Scale / Street.View.PixelsPerUnit, large = size * Mathf.Clamp(Street.Glove.Scale / far, 52, 96); Street.Palm = here ? large * far : 0; if (!here) return;

        bool calm = board.App.Settings.Calm, street = board.Open == null && !mouse.OnUi; var now = new Vector2(mouse.Screen.x, Screen.height - mouse.Screen.y) / board.Scale; var by = known ? now - at : Vector2.zero; at = now;
        shut = Street.Took ? Shut : shut - dt; var next = street ? Street.Presses ? Pose.Point : mouse.Down || shut > 0 ? Pose.Grab : Pose.Open : board.Open is { Dragged: true } ? Pose.Grab : Pose.Point;
        if (next != pose) { Take(next); if (!calm) press.V += next == Pose.Grab ? -2.2f : 2.2f; }

        // It turns and shrinks around the very point that counts, so that this one never leaves the place where the mouse is.
        float want = street ? large : size * Near; var grip = pose == Pose.Point ? tip : Vector2.zero;
        if (!known) { known = true; still = 0; wide = want; hold = grip; lean = new(0); press = new(calm ? 1 : .8f); }
        wide = Feel.Ease(wide, want, 20, dt); hold = Vector2.Lerp(grip, hold, Mathf.Exp(-34 * dt)); press.To(mouse.Down ? .87f : 1, mouse.Down ? 9 : 5, calm ? 1 : .42f, dt); lean.To(calm || dt <= 0 ? 0 : Mathf.Clamp(by.x / dt * .006f, -15, 15), 3, .5f, dt);
        // In a scene nobody needs it. It is back with the first move.
        still = board.Open == null && (Street.Show.Blocking || Street.Show.Finale.Running) && !mouse.Down && by.sqrMagnitude < .01f ? still + dt : 0;

        float scale = wide / Unit * press.X; style.translate = new Translate(now.x, now.y); style.rotate = new Rotate(lean.X); style.scale = new Scale(new Vector2(scale, scale)); style.opacity = Mathf.Clamp01((Rest - still) * 4); hand.style.translate = new Translate(-hold.x * Unit, hold.y * Unit);
    }

    void Take(Pose to) { pose = to; for (int i = 0; i < 3; i++) poses[i].style.visibility = shades[i].style.visibility = i == (int)to ? Visibility.Visible : Visibility.Hidden; }
}
