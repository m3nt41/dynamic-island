using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

namespace Cortex;

// Observa el puntero sin alterar la entrega de eventos a Windows.
internal sealed class DesktopPointerMonitor
{
    const int MouseLowLevel = 14;
    const uint RootOwner = 3;
    readonly Dispatcher dispatcher;
    readonly Action<Point, nint> pressed;
    readonly Action<bool> edgeChanged;
    readonly Action<bool> hoverChanged;
    readonly HookCallback callback;
    nint hook;
    int generation;
    Rect edge = Rect.Empty;
    Rect dockWakeArea = Rect.Empty;
    Rect[]? hover;
    bool onEdge;
    bool inHover;
    bool watchClicks;

    internal DesktopPointerMonitor(Dispatcher dispatcher, Action<Point, nint> pressed,
        Action<bool> edgeChanged, Action<bool> hoverChanged)
    {
        this.dispatcher = dispatcher;
        this.pressed = pressed;
        this.edgeChanged = edgeChanged;
        this.hoverChanged = hoverChanged;
        callback = OnMouse;
    }

    internal bool IsListening => hook != 0;

    internal bool IsAtEdge => (!edge.IsEmpty || !dockWakeArea.IsEmpty) &&
        GetCursorPos(out var point) && ContainsWakeArea(point.X, point.Y);
    internal bool IsInHoverArea => hover is not null && GetCursorPos(out var point) && ContainsHover(point.X, point.Y);

    internal void Watch(Rect screenEdge, Rect dock, bool clicks, Rect[]? hoverAreas)
    {
        watchClicks = clicks;
        hover = hoverAreas;
        if (screenEdge.IsEmpty && dock.IsEmpty && !clicks && hover is null)
        {
            Stop();
            return;
        }
        if (!IsListening)
            hook = SetWindowsHookEx(MouseLowLevel, callback, GetModuleHandle(null), 0);
        if (screenEdge != edge || dock != dockWakeArea)
        {
            edge = screenEdge;
            dockWakeArea = dock;
            ReportEdge(IsAtEdge);
        }
        if (hover is null)
            inHover = false;
        else
            ReportHover(IsInHoverArea);
    }

    internal void Stop()
    {
        ++generation;
        edge = Rect.Empty;
        dockWakeArea = Rect.Empty;
        onEdge = false;
        hover = null;
        inHover = false;
        watchClicks = false;
        if (IsListening)
        {
            UnhookWindowsHookEx(hook);
            hook = 0;
        }
    }

    nint OnMouse(int code, nint message, nint data)
    {
        if (code == 0 && message == 0x0200 && (!edge.IsEmpty || !dockWakeArea.IsEmpty || hover is not null))
        {
            var x = Marshal.ReadInt32(data);
            var y = Marshal.ReadInt32(data, sizeof(int));
            if (!edge.IsEmpty || !dockWakeArea.IsEmpty)
                ReportEdge(ContainsWakeArea(x, y));
            if (hover is not null)
                ReportHover(ContainsHover(x, y));
        }
        else if (code == 0 && watchClicks && message is 0x0201 or 0x0204 or 0x0207 or 0x020B)
        {
            var point = new NativePoint { X = Marshal.ReadInt32(data), Y = Marshal.ReadInt32(data, sizeof(int)) };
            var target = WindowFromPoint(point);
            Dispatch(() => pressed(new Point(point.X, point.Y), target));
        }
        return CallNextHookEx(0, code, message, data);
    }

    bool ContainsWakeArea(int x, int y) => edge.Contains(x, y) || dockWakeArea.Contains(x, y);

    bool ContainsHover(int x, int y)
    {
        if (hover is null)
            return false;
        foreach (var area in hover)
        {
            if (area.Contains(x, y))
                return true;
        }
        return false;
    }

    void ReportHover(bool inside)
    {
        if (inHover == inside)
            return;
        inHover = inside;
        Dispatch(() => hoverChanged(inside));
    }

    void ReportEdge(bool inside)
    {
        if (onEdge == inside)
            return;
        onEdge = inside;
        Dispatch(() => edgeChanged(inside));
    }

    void Dispatch(Action action)
    {
        var current = generation;
        dispatcher.InvokeAsync(() =>
        {
            if (current == generation)
                action();
        }, DispatcherPriority.Input);
    }

    internal static bool IsOwnedPopup(nint hit, nint island) =>
        hit != 0 && hit != island && GetAncestor(hit, RootOwner) == island;

    delegate nint HookCallback(int code, nint message, nint data);

    [StructLayout(LayoutKind.Sequential)]
    struct NativePoint { public int X, Y; }

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW")]
    static extern nint SetWindowsHookEx(int kind, HookCallback callback, nint module, uint thread);
    [DllImport("user32.dll")]
    static extern bool UnhookWindowsHookEx(nint hook);
    [DllImport("user32.dll")]
    static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);
    [DllImport("user32.dll")]
    static extern nint WindowFromPoint(NativePoint point);
    [DllImport("user32.dll")]
    static extern bool GetCursorPos(out NativePoint point);
    [DllImport("user32.dll")]
    static extern nint GetAncestor(nint window, uint flags);
    [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)]
    static extern nint GetModuleHandle(string? name);
}
