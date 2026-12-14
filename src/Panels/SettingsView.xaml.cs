using System;
using System.Globalization;
using System.Windows.Controls;

namespace Cortex.Panels;

public partial class SettingsView : UserControl
{
    bool updatingDock;

    public SettingsView() => InitializeComponent();

    internal event Action<bool>? DockChanged;

    internal void ShowDock(bool bottom)
    {
        RestPreview.Text = DateTime.Now.ToString("HH:mm", CultureInfo.GetCultureInfo("es-ES"));
        updatingDock = true;
        DockPosition.SelectedIndex = bottom ? 1 : 0;
        updatingDock = false;
    }

    void ChangeDock(object sender, SelectionChangedEventArgs e)
    {
        if (!updatingDock && sender is ComboBox { SelectedIndex: >= 0 } position)
            DockChanged?.Invoke(position.SelectedIndex == 1);
    }
}
