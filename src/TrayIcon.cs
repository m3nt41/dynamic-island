using System;
using System.Drawing;
using Forms = System.Windows.Forms;

namespace Cortex;

internal sealed class TrayIcon : IDisposable
{
    readonly Forms.NotifyIcon notification;
    readonly Forms.ContextMenuStrip menu = new();
    readonly Icon? appIcon = Environment.ProcessPath is { } path ? Icon.ExtractAssociatedIcon(path) : null;

    internal TrayIcon(Island island, Action exit)
    {
        var show = menu.Items.Add("Mostrar Cortex");
        var hide = menu.Items.Add("Ocultar en la bandeja");
        menu.Items.Add(new Forms.ToolStripSeparator());
        var quit = menu.Items.Add("Salir de Cortex");
        menu.Opening += (_, _) => hide.Enabled = !island.HiddenInTray;
        show.Click += (_, _) => island.Dispatcher.InvokeAsync(island.ShowFromTray);
        hide.Click += (_, _) => island.Dispatcher.InvokeAsync(island.HideInTray);
        quit.Click += (_, _) => island.Dispatcher.InvokeAsync(exit);

        notification = new Forms.NotifyIcon
        {
            Text = "Cortex",
            Icon = appIcon ?? SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true
        };
        notification.MouseClick += (_, e) =>
        {
            if (e.Button == Forms.MouseButtons.Left)
                island.Dispatcher.InvokeAsync(island.ShowFromTray);
        };
    }

    public void Dispose()
    {
        notification.Dispose();
        menu.Dispose();
        appIcon?.Dispose();
    }
}
