using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Cortex.Media;

namespace Cortex.Panels;

public partial class MusicView : UserControl
{
    internal static readonly Color Tone = Color.FromRgb(175, 245, 212);
    const double TimelineTolerance = .5;
    readonly WindowsMediaSessions media;
    readonly SystemVolume volume;
    readonly DispatcherTimer progress = new();
    readonly Brush coverFallback;
    MediaSessionState state = new();
    long positionTimestamp = Stopwatch.GetTimestamp();
    double positionAtTimestamp, playbackRate;
    bool updatingSeek, seeking, updatingVolume;

    internal MusicView(WindowsMediaSessions media, SystemVolume volume)
    {
        this.media = media;
        this.volume = volume;
        InitializeComponent();
        coverFallback = (Brush)FindResource("Cover0");
        progress.Tick += (_, _) => RefreshProgress();
        IsVisibleChanged += (_, _) => RefreshProgress();
        Seek.AddHandler(Thumb.DragStartedEvent, new DragStartedEventHandler((_, _) =>
        {
            seeking = true;
            progress.Stop();
        }));
        Seek.AddHandler(Thumb.DragCompletedEvent, new DragCompletedEventHandler(FinishSeek));
        ShowMedia(media.State);
        ShowVolume(volume.State);
    }

    internal void ShowMedia(MediaSessionState updated)
    {
        if (state.Source != updated.Source || state.Title != updated.Title || state.Cover != updated.Cover || Cover.Background is null)
            Cover.Background = updated.Cover is null ? coverFallback : new ImageBrush(updated.Cover) { Stretch = Stretch.UniformToFill };
        SyncTimeline(updated);
        state = updated;
        SourceLabel.Text = updated.AppName.Length == 0 ? "WINDOWS" : updated.AppName;
        TrackName.Text = updated.Title.Length == 0
            ? updated.Source.Length == 0 ? "Sin sesión multimedia" : "Sin título"
            : updated.Title;
        Artist.Text = updated.Artist;
        PlayButton.IsEnabled = updated.CanPlayPause;
        PlayGlyph.Data = (Geometry)FindResource(updated.Playing ? "PauseIcon" : "PlayIcon");
        AutomationProperties.SetName(PlayButton, updated.Playing ? "Pausar" : "Reproducir");
        Previous.IsEnabled = updated.CanPrevious;
        Next.IsEnabled = updated.CanNext;
        Repeat.IsEnabled = updated.CanRepeat;
        Repeat.IsChecked = updated.Repeating;
        Seek.IsEnabled = updated.CanSeek;
        RefreshProgress();
    }

    internal void ShowVolume(VolumeState? current)
    {
        updatingVolume = true;
        Volume.IsEnabled = MuteButton.IsEnabled = current is not null;
        var level = current?.AudibleLevel ?? 0;
        if (!Volume.IsMouseCaptureWithin)
            Volume.Value = level * 100;
        VolumeLabel.Text = current is null ? "—" : $"{level * 100:0}%";
        VolumeGlyph.Data = (Geometry)FindResource(VolumeIcon(current));
        AutomationProperties.SetName(MuteButton, current?.Muted == true ? "Activar sonido" : "Silenciar");
        updatingVolume = false;
    }

    internal static string VolumeIcon(VolumeState? state) => state is null || state.AudibleLevel == 0
        ? "MuteIcon" : state.AudibleLevel < .5f ? "LowVolumeIcon" : "VolumeIcon";

    void SyncTimeline(MediaSessionState updated)
    {
        var now = Stopwatch.GetTimestamp();
        var rate = updated.Playing && double.IsFinite(updated.Rate) ? updated.Rate : 0;
        var position = updated.Position.TotalSeconds;
        if (updated.UpdatedAt != default)
            position += Math.Max(0, (DateTimeOffset.UtcNow - updated.UpdatedAt).TotalSeconds) * rate;

        if (rate != 0 && rate == playbackRate && state.Source == updated.Source &&
            state.Title == updated.Title && state.Artist == updated.Artist && state.Duration == updated.Duration &&
            Math.Abs(position - PlaybackPosition(now)) < TimelineTolerance)
            return;

        // Los pequeños desfases de los informes de Windows no reinician el segundo visible.
        positionTimestamp = now;
        positionAtTimestamp = position;
        playbackRate = rate;
    }

    double PlaybackPosition(long now) => positionAtTimestamp + Stopwatch.GetElapsedTime(positionTimestamp, now).TotalSeconds * playbackRate;

    void RefreshProgress()
    {
        progress.Stop();
        if (seeking)
            return;
        var total = Math.Max(0, state.Duration.TotalSeconds);
        var elapsed = Math.Clamp(PlaybackPosition(Stopwatch.GetTimestamp()), 0, total);

        updatingSeek = true;
        Seek.Maximum = total > 0 ? total : 1;
        Seek.Value = elapsed;
        updatingSeek = false;
        ShowPosition();

        if (!IsVisible || total == 0 || playbackRate == 0 ||
            (playbackRate > 0 ? elapsed >= total : elapsed <= 0))
            return;

        var second = Math.Floor(elapsed);
        var boundary = playbackRate > 0 ? Math.Min(second + 1, total) : second;
        progress.Interval = TimeSpan.FromSeconds(Math.Clamp((boundary - elapsed) / playbackRate, .015, 1));
        progress.Start();
    }

    void ShowPosition()
    {
        var durationKnown = state.Duration > TimeSpan.Zero;
        var elapsedSeconds = Math.Floor(Seek.Value);
        var total = state.Duration.TotalSeconds;
        Elapsed.Text = durationKnown ? FormatDuration(elapsedSeconds) : "—";
        Remaining.Text = durationKnown ? "−" + FormatDuration(Seek.Value >= total ? 0 : Math.Ceiling(total) - elapsedSeconds) : "—";
    }

    static string FormatDuration(double seconds)
    {
        var time = TimeSpan.FromSeconds(seconds);
        return time.TotalHours >= 1 ? time.ToString(@"h\:mm\:ss") : time.ToString(@"mm\:ss");
    }

    async void PreviousTrack(object sender, RoutedEventArgs e) => await media.SkipAsync(false);
    async void NextTrack(object sender, RoutedEventArgs e) => await media.SkipAsync(true);
    async void PlayTrack(object sender, RoutedEventArgs e) => await media.PlayPauseAsync();
    async void RepeatTrack(object sender, RoutedEventArgs e) => await media.RepeatAsync(Repeat.IsChecked == true);

    async void SeekChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (Remaining is null || updatingSeek)
            return;
        ShowPosition();
        if (!seeking && Seek.IsEnabled)
            await media.SeekAsync(TimeSpan.FromSeconds(Seek.Value));
    }

    async void FinishSeek(object sender, DragCompletedEventArgs e)
    {
        seeking = false;
        if (!e.Canceled && Seek.IsEnabled)
        {
            await media.SeekAsync(TimeSpan.FromSeconds(Seek.Value));
            if (!seeking)
                RefreshProgress();
        }
        else
            RefreshProgress();
    }

    void VolumeChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!updatingVolume && VolumeLabel is not null)
            volume.SetLevel((float)e.NewValue / 100);
    }

    void Mute(object sender, RoutedEventArgs e) => volume.ToggleMute();
}
