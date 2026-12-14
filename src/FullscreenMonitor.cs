using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

namespace Cortex;

internal sealed class FullscreenMonitor(Dispatcher dispatcher, Action<Rect> changed)
{
    const uint Foreground = 0x0003;
    const uint Destroy = 0x8001;
    const uint Location = 0x800B;
    const uint SkipOwnProcess = 2;
    const uint PrimaryMonitor = 1;
    const uint ExtendedFrameBounds = 9;
    const int WindowStyle = -16;
    const int Caption = 0x00C00000;
    WinEventCallback? callback;
    nint foregroundHook, locationHook, destroyHook, observed;
    DispatcherOperation? refresh;
    Rect previous = Rect.Empty;

    internal void Start()
    {
        // El delegado debe vivir tanto como los enlaces registrados en Windows.
        callback = OnWindowEvent;
        foregroundHook = Register(Foreground);
        Refresh();
    }

    internal void ScheduleRefresh()
    {
        if (callback is null)
            return;
        refresh ??= dispatcher.InvokeAsync(() =>
        {
            refresh = null;
            Refresh();
        }, DispatcherPriority.Background);
    }

    internal void Stop()
    {
        refresh?.Abort();
        refresh = null;
        Release(ref foregroundHook);
        Release(ref locationHook);
        Release(ref destroyHook);
        callback = null;
    }

    void Refresh()
    {
        var active = GetForegroundWindow();
        var thread = GetWindowThreadProcessId(active, out var process);
        // Si se activa el panel de Cortex, se conserva la aplicación que quedó debajo.
        if (active != 0 && process != Environment.ProcessId && active != observed)
        {
            Release(ref locationHook);
            Release(ref destroyHook);
            observed = active;
            if (thread != 0)
            {
                locationHook = Register(Location, process, thread);
                destroyHook = Register(Destroy, process, thread);
            }
        }

        var bounds = FindFullscreenBounds(observed);
        if (bounds == previous)
            return;

        previous = bounds;
        changed(bounds);
    }

    void OnWindowEvent(nint hook, uint kind, nint window, int objectId, int childId, uint thread, uint time)
    {
        if (kind == Foreground || (window == observed && objectId == 0 && childId == 0))
            ScheduleRefresh();
    }

    nint Register(uint kind, uint process = 0, uint thread = 0) =>
        SetWinEventHook(kind, kind, 0, callback!, process, thread, SkipOwnProcess);

    static void Release(ref nint hook)
    {
        if (hook != 0)
            UnhookWinEvent(hook);
        hook = 0;
    }

    static Rect FindFullscreenBounds(nint window)
    {
        if (window == 0 || window == GetDesktopWindow() || window == GetShellWindow() ||
            !IsWindowVisible(window) || IsIconic(window) ||
            (IsZoomed(window) && (GetWindowLong(window, WindowStyle) & Caption) == Caption))
            return Rect.Empty;

        var screen = GetPrimaryBounds();
        if (screen.IsEmpty)
            return Rect.Empty;

        if (DwmGetWindowAttribute(window, ExtendedFrameBounds, out var frame, (uint)Marshal.SizeOf<NativeRect>()) != 0 &&
            !GetWindowRect(window, out frame))
            return Rect.Empty;

        const int tolerance = 2;
        if (Math.Abs(frame.Left - screen.Left) > tolerance || Math.Abs(frame.Top - screen.Top) > tolerance ||
            Math.Abs(frame.Right - screen.Right) > tolerance || Math.Abs(frame.Bottom - screen.Bottom) > tolerance)
            return Rect.Empty;

        return screen;
    }

    internal static Rect GetPrimaryBounds()
    {
        var monitor = new MonitorInfo { Size = (uint)Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(MonitorFromPoint(default, PrimaryMonitor), ref monitor))
            return Rect.Empty;
        var screen = monitor.Screen;
        return new Rect(screen.Left, screen.Top, screen.Right - screen.Left, screen.Bottom - screen.Top);
    }

    delegate void WinEventCallback(nint hook, uint kind, nint window, int objectId, int childId, uint thread, uint time);

    [StructLayout(LayoutKind.Sequential)]
    struct NativePoint { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    struct NativeRect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    struct MonitorInfo { public uint Size; public NativeRect Screen, Work; public uint Flags; }

    [DllImport("user32.dll")]
    static extern nint SetWinEventHook(uint first, uint last, nint module, WinEventCallback callback, uint process, uint thread, uint flags);
    [DllImport("user32.dll")]
    static extern bool UnhookWinEvent(nint hook);
    [DllImport("user32.dll")]
    static extern nint GetForegroundWindow();
    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(nint window, out uint process);
    [DllImport("user32.dll")]
    static extern nint GetDesktopWindow();
    [DllImport("user32.dll")]
    static extern nint GetShellWindow();
    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(nint window);
    [DllImport("user32.dll")]
    static extern bool IsIconic(nint window);
    [DllImport("user32.dll")]
    static extern bool IsZoomed(nint window);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    static extern int GetWindowLong(nint window, int index);
    [DllImport("user32.dll")]
    static extern nint MonitorFromPoint(NativePoint point, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
    [DllImport("user32.dll")]
    static extern bool GetWindowRect(nint window, out NativeRect rect);
    [DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(nint window, uint attribute, out NativeRect rect, uint size);
}
