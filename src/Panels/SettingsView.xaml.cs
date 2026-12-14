using System;
using System.Windows.Controls;

namespace Cortex.Panels;

public partial class SettingsView : UserControl
{
    bool updatingPreferences;
    IslandPreferences preferences;

    internal SettingsView(IslandPreferences preferences)
    {
        this.preferences = preferences;
        updatingPreferences = true;
        InitializeComponent();
        ShowPreferences(preferences);
    }

    internal event Action<IslandPreferences>? PreferencesChanged;

    internal void ShowPreferences(IslandPreferences updated)
    {
        preferences = updated;
        updatingPreferences = true;
        DockPosition.SelectedIndex = updated.DockedAtBottom ? 1 : 0;
        CompactContent.SelectedValue = updated.CompactContent;
        ExpandedContent.SelectedValue = updated.ExpandedContent;
        updatingPreferences = false;
    }

    internal void ShowClockPreview(DateTime now)
    {
        var (prefix, main) = IslandClock.Format(now, preferences.CompactContent);
        RestPreview.Text = preferences.CompactContent == IslandContent.Empty ? "Vacía" : prefix + main;
    }

    void ChangePreferences(object sender, SelectionChangedEventArgs e)
    {
        if (updatingPreferences || DockPosition.SelectedIndex < 0
            || CompactContent.SelectedValue is not IslandContent compact
            || ExpandedContent.SelectedValue is not IslandContent expanded)
            return;

        PreferencesChanged?.Invoke(preferences with
        {
            DockedAtBottom = DockPosition.SelectedIndex == 1,
            CompactContent = compact,
            ExpandedContent = expanded
        });
    }
}
