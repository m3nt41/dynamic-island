using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;

namespace Cortex.Panels;

// Observa pulsaciones solo mientras el panel está abierto y deja que Windows las entregue normalmente.
internal sealed class OutsideClickMonitor
{
    const int MouseLowLevel = 14;
    const uint RootOwner = 3;
    readonly Dispatcher dispatcher;
    readonly Action<Point> pressed;
    readonly HookCallback callback;
    nint hook;
    int generation;

    internal OutsideClickMonitor(Dispatcher dispatcher, Action<Point> pressed)
    {
        this.dispatcher = dispatcher;
        this.pressed = pressed;
        callback = OnMouse;
    }

    internal bool IsListening => hook != 0;

    internal void Start()
    {
        if (!IsListening)
            hook = SetWindowsHookEx(MouseLowLevel, callback, GetModuleHandle(null), 0);
    }

    internal void Stop()
    {
        ++generation;
        if (IsListening)
        {
            UnhookWindowsHookEx(hook);
            hook = 0;
        }
    }

    nint OnMouse(int code, nint message, nint data)
    {
        // WM_LBUTTONDOWN, WM_RBUTTONDOWN, WM_MBUTTONDOWN y WM_XBUTTONDOWN.
        if (code == 0 && message is 0x0201 or 0x0204 or 0x0207 or 0x020B)
        {
            var point = new Point(Marshal.ReadInt32(data), Marshal.ReadInt32(data, sizeof(int)));
            var current = generation;
            dispatcher.InvokeAsync(() =>
            {
                if (current == generation)
                    pressed(point);
            }, DispatcherPriority.Input);
        }
        return CallNextHookEx(0, code, message, data);
    }

    internal static bool IsOwnedPopup(Point point, nint island, nint panel)
    {
        var hit = WindowFromPoint(new NativePoint { X = (int)point.X, Y = (int)point.Y });
        return hit != 0 && hit != island && hit != panel && GetAncestor(hit, RootOwner) == island;
    }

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
    static extern nint GetAncestor(nint window, uint flags);
    [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", CharSet = CharSet.Unicode)]
    static extern nint GetModuleHandle(string? name);
}
