using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Cortex.Media;
using Cortex.Panels;

namespace Cortex;

public partial class Island
{
    WindowsMediaSessions media = null!;
    SystemVolume systemVolume = null!;
    bool updatingVolume;
    bool draggingVolume;
    bool playbackIndicator;
    bool VolumeIsOpen => VolumeTray.Visibility == Visibility.Visible;
    bool IsOverQuickControls => QuickPopup.IsOpen && (QuickBar.IsMouseOver || VolumeTray.IsMouseOver || draggingVolume);

    void InitializeAudio()
    {
        media = new WindowsMediaSessions(Dispatcher);
        systemVolume = new SystemVolume(Dispatcher);
        QuickPopup.CustomPopupPlacementCallback = PlaceQuickControls;
        QuickPopup.Opened += (_, _) => RefreshPointerAfterLayout();
        QuickPopup.Closed += (_, _) => WatchPointer();
        SyncQuickActions(media.State);
        VolumeSpeaker.IsEnabled = false;
        media.Changed += state =>
        {
            playingTrack = state.Playing && !string.IsNullOrWhiteSpace(state.Title) ? state.Title : null;
            SyncQuickActions(state);
            if (playbackIndicator != state.Playing)
            {
                playbackIndicator = state.Playing;
                QuickPlayGlyph.Data = (Geometry)FindResource(state.Playing ? "PauseIcon" : "PlayIcon");
                var action = state.Playing ? "Pausar" : "Reproducir";
                AutomationProperties.SetName(QuickPlay, action);
                QuickPlay.ToolTip = action;
                var color = state.Playing ? Color.FromRgb(119, 190, 255) : Color.FromRgb(173, 255, 202);
                var brush = new SolidColorBrush(color);
                brush.Freeze();
                StatusLamp.Stroke = brush;
                var glow = (DropShadowEffect)StatusLamp.Effect.CloneCurrentValue();
                glow.Color = color;
                glow.Freeze();
                StatusLamp.Effect = glow;
                UpdateStatusLamp();
            }
            panel?.ShowMedia(state);
            if (IsVisible)
                RenderContent(DateTime.Now);
        };
        systemVolume.Changed += ShowSystemVolume;
    }

    void StartAudio()
    {
        systemVolume.Start();
        _ = media.StartAsync();
    }

    void StopAudio()
    {
        CloseQuickControls();
        systemVolume.Dispose();
        media.Dispose();
    }

    void UpdateStatusLamp()
    {
        StatusLamp.Visibility = preferences.ShowStatusLamp ? Visibility.Visible : Visibility.Collapsed;
        panel?.ShowPlaybackIndicator(playbackIndicator);
    }

    void SyncQuickActions(MediaSessionState state)
    {
        QuickPrevious.IsEnabled = state.CanPrevious;
        QuickNext.IsEnabled = state.CanNext;
        QuickPlay.IsEnabled = state.CanPlayPause;
        UpdateQuickControls();
    }

    void UpdateQuickControls()
    {
        if (!closing && !HiddenInTray && IsVisible && expanded && !hiding && notice is null &&
            !Pill.ContextMenu.IsOpen && panel?.IsVisible != true &&
            (VolumeSpeaker.IsEnabled || QuickPrevious.IsEnabled || QuickNext.IsEnabled || QuickPlay.IsEnabled))
            QuickPopup.IsOpen = true;
        else
            CloseQuickControls();
    }

    void ArrangeQuickControls(bool bottom)
    {
        Grid.SetRow(QuickBar, bottom ? 1 : 0);
        Grid.SetRow(VolumeTray, bottom ? 0 : 1);
        VolumeTray.Margin = bottom ? new Thickness(0, 0, 0, 4) : new Thickness(0, 4, 0, 0);
        QuickBarFlip.ScaleY = bottom ? -1 : 1;
        QuickBarSurface.Fill = (Brush)FindResource(bottom ? "QuickUpperFill" : "QuickLowerFill");
    }

    CustomPopupPlacement[] PlaceQuickControls(Size popup, Size target, Point offset)
    {
        var bottom = preferences.DockedAtBottom;
        var edge = Pill.TranslatePoint(new Point(0, bottom ? 0 : Pill.ActualHeight), IslandSurface).Y;
        var scale = VisualTreeHelper.GetDpi(IslandSurface).DpiScaleY;
        // Solapa el trazo inferior o superior de la cápsula para que forme un solo contorno.
        var y = bottom ? (edge + 1.5) * scale - popup.Height : (edge - 1.5) * scale;
        return [new(new Point((target.Width - popup.Width) / 2, y), PopupPrimaryAxis.Horizontal)];
    }

    void ShowSystemVolume(VolumeState? state)
    {
        updatingVolume = true;
        if (!draggingVolume)
            MiniVolume.Value = (state?.AudibleLevel ?? 0) * 100;
        MiniVolume.IsEnabled = state is not null;
        updatingVolume = false;
        SpeakerGlyph.Data = (Geometry)FindResource(MusicView.VolumeIcon(state));
        VolumeSpeaker.IsEnabled = state is not null;
        if (state is null)
            CloseVolumeTray();
        UpdateQuickControls();
        panel?.ShowVolume(state);
    }

    void ToggleVolumeTray(object sender, RoutedEventArgs e)
    {
        if (!QuickPopup.IsOpen || !VolumeSpeaker.IsEnabled)
            return;
        e.Handled = true;
        if (VolumeIsOpen)
        {
            CloseVolumeTray();
            return;
        }
        VolumeTray.Visibility = Visibility.Visible;
        SetVolumeToggleLabel("Ocultar volumen");
        WatchPointer();
        RefreshPointerAfterLayout();
    }

    void CloseVolumeTray()
    {
        if (!VolumeIsOpen)
            return;
        draggingVolume = false;
        if (MiniVolume.IsMouseCaptured)
            MiniVolume.ReleaseMouseCapture();
        VolumeTray.Visibility = Visibility.Collapsed;
        SetVolumeToggleLabel("Mostrar volumen");
        WatchPointer();
        RefreshPointerAfterLayout();
    }

    void SetVolumeToggleLabel(string label)
    {
        AutomationProperties.SetName(VolumeSpeaker, label);
        VolumeSpeaker.ToolTip = label;
    }

    void CloseQuickControls()
    {
        CloseVolumeTray();
        QuickPopup.IsOpen = false;
    }

    void KeepQuickControlsOpen(object sender, MouseEventArgs e) => collapse.Stop();

    void RefreshPointerAfterLayout() => Dispatcher.InvokeAsync(WatchPointer, DispatcherPriority.Loaded);

    async void QuickPreviousTrack(object sender, RoutedEventArgs e) => await media.SkipAsync(false);
    async void QuickNextTrack(object sender, RoutedEventArgs e) => await media.SkipAsync(true);
    async void QuickPlayPause(object sender, RoutedEventArgs e) => await media.PlayPauseAsync();

    void MiniVolumeChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!updatingVolume && systemVolume is not null)
            systemVolume.SetLevel((float)e.NewValue / 100);
    }

    void BeginVolumeDrag(object sender, MouseButtonEventArgs e)
    {
        MiniVolume.Focus();
        if (!MiniVolume.CaptureMouse())
            return;
        collapse.Stop();
        draggingVolume = true;
        SetVolumeAtPointer(e);
        e.Handled = true;
    }

    void MoveVolumeDrag(object sender, MouseEventArgs e)
    {
        if (draggingVolume)
            SetVolumeAtPointer(e);
    }

    void EndVolumeDrag(object sender, MouseButtonEventArgs e)
    {
        if (!draggingVolume)
            return;
        SetVolumeAtPointer(e);
        MiniVolume.ReleaseMouseCapture();
        e.Handled = true;
    }

    void VolumeCaptureLost(object sender, MouseEventArgs e)
    {
        if (!draggingVolume)
            return;
        draggingVolume = false;
        ShowSystemVolume(systemVolume.State);
        if (!IsOverQuickControls)
            ScheduleCollapse();
    }

    void SetVolumeAtPointer(MouseEventArgs e)
    {
        if (MiniVolume.Template.FindName("PART_Track", MiniVolume) is not Track track)
            return;
        var thumbRadius = (track.Thumb?.ActualWidth ?? 0) / 2;
        var width = track.ActualWidth - 2 * thumbRadius;
        if (width > 0)
            MiniVolume.Value = MiniVolume.Maximum * Math.Clamp((e.GetPosition(track).X - thumbRadius) / width, 0, 1);
    }
}
