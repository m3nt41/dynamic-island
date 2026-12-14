using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Cortex.Panels;

public partial class SettingsView : UserControl
{
    bool updatingPreferences;
    bool playing;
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
        CompactMusic.IsChecked = updated.ShowMusicInCompactView;
        ExpandedMusic.IsChecked = updated.ShowMusicInExpandedView;
        ShowNotices.IsChecked = updated.ShowNotices;
        VisibilityMode.SelectedValue = updated.VisibilityMode;
        StatusEnabled.IsChecked = updated.ShowStatusLamp;
        updatingPreferences = false;
        ShowPlaybackIndicator(playing);
    }

    internal void ShowPlaybackIndicator(bool musicPlaying)
    {
        playing = musicPlaying;
        StatusPreview.Text = preferences.ShowStatusLamp ? (playing ? "Música" : "En reposo") : "Apagado";
        StatusPreview.Foreground = !preferences.ShowStatusLamp ? Brushes.LightGray
            : new SolidColorBrush(playing ? Color.FromRgb(119, 190, 255) : Color.FromRgb(173, 255, 202));
    }

    internal void ShowClockPreview(DateTime now)
    {
        var (prefix, main) = IslandClock.Format(now, preferences.CompactContent);
        RestPreview.Text = preferences.CompactContent == IslandContent.Empty ? "Vacía" : prefix + main;
    }

    void ChangePreferences(object sender, RoutedEventArgs e)
    {
        if (updatingPreferences || DockPosition.SelectedIndex < 0
            || CompactContent.SelectedValue is not IslandContent compact
            || ExpandedContent.SelectedValue is not IslandContent expanded
            || VisibilityMode.SelectedValue is not IslandVisibility visibility)
            return;

        PreferencesChanged?.Invoke(preferences with
        {
            DockedAtBottom = DockPosition.SelectedIndex == 1,
            CompactContent = compact,
            ExpandedContent = expanded,
            ShowMusicInCompactView = CompactMusic.IsChecked == true,
            ShowMusicInExpandedView = ExpandedMusic.IsChecked == true,
            ShowNotices = ShowNotices.IsChecked == true,
            ShowStatusLamp = StatusEnabled.IsChecked == true,
            VisibilityMode = visibility
        });
    }
}
