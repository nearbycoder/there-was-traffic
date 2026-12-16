using System;
using System.Runtime.InteropServices;

namespace Traffic;

/// <summary>
/// The arrow of the system. Cursor.visible only tells what the game has asked for. Over the Dock, a notification or another window the arrow is there all the same, and not every system
/// says that the mouse has left the picture. So the system itself is asked what is on the screen.
/// </summary>
public static class Arrow
{
    /// <summary>The game has hidden it, but it is there.</summary>
    public static bool Stays { get { bool there; try { there = There(); } catch (Exception) { return false; } Goes |= !there; return there; } }
    /// <summary>It has been away at least once. Before that nobody knows whether it can be hidden at all.</summary>
    public static bool Goes { get; private set; }
    /// <summary>The game is in front of everything else. On a Mac Unity takes that for granted when it starts, but the window may have opened behind others.</summary>
    public static bool InFront { get { if (!UnityEngine.Application.isFocused) return false; try { return Front(); } catch (Exception) { return true; } } }

#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
    const string Graphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics", Objects = "/usr/lib/libobjc.A.dylib";
    [DllImport(Graphics)] static extern int CGCursorIsVisible();
    [DllImport(Graphics)] static extern byte CGEventSourceButtonState(int from, uint button);
    [DllImport(Objects)] static extern IntPtr objc_getClass(string name);
    [DllImport(Objects)] static extern IntPtr sel_registerName(string name);
    [DllImport(Objects, EntryPoint = "objc_msgSend")] static extern IntPtr Get(IntPtr from, IntPtr what);
    [DllImport(Objects, EntryPoint = "objc_msgSend")] static extern byte Ask(IntPtr whom, IntPtr what);
    static IntPtr app, active;
    static bool There() => CGCursorIsVisible() != 0;
    /// <summary>The left button is down, even if somebody does that from another computer.</summary>
    public static bool Holds => CGEventSourceButtonState(0, 0) != 0;
    static bool Front() { if (app == IntPtr.Zero) { app = Get(objc_getClass("NSApplication"), sel_registerName("sharedApplication")); active = sel_registerName("isActive"); } return Ask(app, active) != 0; }
#elif UNITY_STANDALONE_WIN && !UNITY_EDITOR
    [StructLayout(LayoutKind.Sequential)] struct Info { public int Size, Flags; public IntPtr Shape; public int X, Y; }
    [DllImport("user32.dll")] static extern bool GetCursorInfo(ref Info info);
    static bool There() { var i = new Info { Size = Marshal.SizeOf<Info>() }; return GetCursorInfo(ref i) && (i.Flags & 1) != 0; }
    static bool Front() => true;
    public static bool Holds => false;   // here TrySyncDevice knows about that, too
#elif UNITY_STANDALONE_LINUX && !UNITY_EDITOR
    // The place of the mouse stays the last one in the window when it has left, so the X server is asked what lies under it. Under Wayland that is a small server for games like this one
    // (XWayland), and it says that there is nothing when the mouse is over none of its windows.
    const string X = "libX11.so.6"; const float Every = .05f;
    delegate int Trouble(IntPtr server, IntPtr what);
    [DllImport(X)] static extern IntPtr XOpenDisplay(IntPtr name);
    [DllImport(X)] static extern IntPtr XDefaultRootWindow(IntPtr server);
    [DllImport(X)] static extern int XQueryPointer(IntPtr server, IntPtr of, out IntPtr root, out IntPtr over, out int x, out int y, out int inX, out int inY, out uint held);
    [DllImport(X)] static extern IntPtr XInternAtom(IntPtr server, string name, int known);
    [DllImport(X)] static extern int XGetWindowProperty(IntPtr server, IntPtr of, IntPtr what, IntPtr from, IntPtr length, int delete, IntPtr kind, out IntPtr type, out int format, out IntPtr items, out IntPtr left, out IntPtr data);
    [DllImport(X)] static extern int XFree(IntPtr data);
    [DllImport(X)] static extern IntPtr XSetErrorHandler(IntPtr handler);
    static readonly Trouble ignore = (_, _) => 0;   // a window may close while it is being asked; without this the game would close with it
    static IntPtr server, pid, under; static float next; static bool off, found, ours = true;

    static bool There() => false;
    /// <summary>The window of the game is the one under the mouse, or nobody can tell.</summary>
    static bool Front()
    {
        float now = UnityEngine.Time.unscaledTime; if (off) return true; if (now < next) return ours || !found; next = now + Every; off = true;   // whatever goes wrong here goes wrong only once
        if (server == IntPtr.Zero) { if ((server = XOpenDisplay(IntPtr.Zero)) == IntPtr.Zero) return true; pid = XInternAtom(server, "_NET_WM_PID", 0); }
        var before = XSetErrorHandler(Marshal.GetFunctionPointerForDelegate(ignore)); IntPtr root = XDefaultRootWindow(server), at = root; bool mine = false;
        try
        {
            for (int deep = 0; deep < 9 && XQueryPointer(server, at, out _, out var over, out _, out _, out _, out _, out _) != 0 && over != IntPtr.Zero; deep++) { at = over; mine |= at == under ? ours : Mine(at); }
        }
        finally { XSetErrorHandler(before); }
        under = at; ours = mine; found |= mine; off = false; return ours || !found;
    }
    static bool Mine(IntPtr window)
    {
        if (XGetWindowProperty(server, window, pid, IntPtr.Zero, new IntPtr(1), 0, IntPtr.Zero, out _, out int format, out var items, out _, out var data) != 0 || data == IntPtr.Zero) return false;
        bool mine = format == 32 && items != IntPtr.Zero && Marshal.ReadInt32(data) == Environment.ProcessId; XFree(data); return mine;
    }
#elif UNITY_WEBGL && !UNITY_EDITOR
    // The page hides it over the picture only.
    [DllImport("__Internal")] static extern int TrafficOver();
    static bool There() => TrafficOver() == 0;
    static bool Front() => true;
#else
    static bool There() => false;
    static bool Front() => true;
#endif
}
