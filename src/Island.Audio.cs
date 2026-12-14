using System;
using System.Windows;
using System.Windows.Automation;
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
    readonly DispatcherTimer volumeGrace = new() { Interval = TimeSpan.FromMilliseconds(140) };
    WindowsMediaSessions media = null!;
    SystemVolume systemVolume = null!;
    bool updatingVolume;
    bool draggingVolume;
    bool playbackIndicator;

    void InitializeAudio()
    {
        media = new WindowsMediaSessions(Dispatcher);
        systemVolume = new SystemVolume(Dispatcher);
        media.Changed += state =>
        {
            playingTrack = state.Playing && !string.IsNullOrWhiteSpace(state.Title) ? state.Title : null;
            if (playbackIndicator != state.Playing)
            {
                playbackIndicator = state.Playing;
                var color = state.Playing ? Color.FromRgb(119, 190, 255) : Color.FromRgb(173, 255, 202);
                var brush = new SolidColorBrush(color);
                brush.Freeze();
                StatusLamp.Fill = brush;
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
        volumeGrace.Tick += (_, _) =>
        {
            volumeGrace.Stop();
            if (!VolumeSpeaker.IsMouseOver && !VolumeTray.IsMouseOver && !draggingVolume)
                CloseVolumeTray();
        };
    }

    void StartAudio()
    {
        systemVolume.Start();
        _ = media.StartAsync();
    }

    void StopAudio()
    {
        CloseVolumeTray();
        systemVolume.Dispose();
        media.Dispose();
    }

    void UpdateStatusLamp()
    {
        StatusLamp.Visibility = preferences.ShowStatusLamp ? Visibility.Visible : Visibility.Collapsed;
        panel?.ShowPlaybackIndicator(playbackIndicator);
    }

    void UpdateSpeaker()
    {
        var show = expanded && systemVolume.State is not null && notice is null;
        VolumeSpeaker.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
        Readout.Margin = new Thickness(show ? 91 : 48, 0, 30, 0);
        if (!show)
            CloseVolumeTray();
    }

    void ShowSystemVolume(VolumeState? state)
    {
        updatingVolume = true;
        if (!draggingVolume)
            MiniVolume.Value = (state?.AudibleLevel ?? 0) * 100;
        MiniVolume.IsEnabled = state is not null;
        updatingVolume = false;
        SpeakerGlyph.Data = (Geometry)FindResource(MusicView.VolumeIcon(state));
        AutomationProperties.SetName(VolumeSpeaker, state?.Muted == true ? "Activar sonido" : "Silenciar");
        UpdateSpeaker();
        panel?.ShowVolume(state);
    }

    void OpenVolumeTray(object sender, MouseEventArgs e)
    {
        if (!expanded || hiding || notice is not null || systemVolume.State is null)
            return;
        volumeGrace.Stop();
        collapse.Stop();
        VolumePopup.Placement = preferences.DockedAtBottom ? PlacementMode.Top : PlacementMode.Bottom;
        VolumePopup.VerticalOffset = preferences.DockedAtBottom ? -4 : 4;
        VolumePopup.IsOpen = true;
    }

    void KeepVolumeOpen(object sender, MouseEventArgs e)
    {
        volumeGrace.Stop();
        collapse.Stop();
    }

    void ScheduleVolumeClose(object sender, MouseEventArgs e)
    {
        if (VolumePopup.IsOpen)
            volumeGrace.Start();
    }

    void CloseVolumeTray()
    {
        volumeGrace.Stop();
        draggingVolume = false;
        if (MiniVolume.IsMouseCaptured)
            MiniVolume.ReleaseMouseCapture();
        VolumePopup.IsOpen = false;
    }

    void VolumePopupChanged(object? sender, EventArgs e)
    {
        if (closing)
            return;
        if (panel?.IsVisible == true)
            panel.Place(GetWorkArea(), preferences.DockedAtBottom, VolumePopup.IsOpen);
        WatchPointer();
        if (expanded && !VolumePopup.IsOpen && IsVisible)
            ScheduleCollapse();
    }

    void MuteSystemVolume(object sender, RoutedEventArgs e)
    {
        e.Handled = true;
        systemVolume.ToggleMute();
    }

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
        volumeGrace.Stop();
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
        if (!VolumeTray.IsMouseOver && !VolumeSpeaker.IsMouseOver)
            volumeGrace.Start();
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
