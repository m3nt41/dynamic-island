using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace Cortex.Panels;

public partial class MusicView : UserControl
{
    sealed record Track(string Name, string Artist, int Seconds, Color Tone, Brush Art)
    {
        public string DisplayLength => TimeSpan.FromSeconds(Seconds).ToString(@"m\:ss");
    }

    readonly Track[] tracks;
    int current;
    bool playing;
    double audibleVolume = 60;

    public MusicView()
    {
        InitializeComponent();
        tracks =
        [
            new("Marea", "Nara Sol", 32, Color.FromRgb(175, 245, 212), (Brush)FindResource("Cover0")),
            new("Órbita", "Vega Luz", 24, Color.FromRgb(209, 189, 255), (Brush)FindResource("Cover1")),
            new("Dunas", "Ángeles y los Viajeros", 24, Color.FromRgb(255, 202, 147), (Brush)FindResource("Cover2"))
        ];
        Queue.ItemsSource = tracks;
        ShowTrack(0);
    }

    internal Color Tone => tracks[current].Tone;
    internal event Action<Color>? ToneChanged;
    internal event Action<string?>? PlayingTrackChanged;

    void ShowTrack(int index)
    {
        current = index;
        var track = tracks[index];
        SourceLabel.Text = $"CORTEX / {index + 1:00}";
        TrackName.Text = track.Name;
        Artist.Text = track.Artist;
        Cover.Background = track.Art;
        Seek.Maximum = track.Seconds;
        Seek.Value = 0;
        ShowPosition();
        var color = new SolidColorBrush(track.Tone);
        color.Freeze();
        Resources["PanelAccent"] = color;
        ToneChanged?.Invoke(track.Tone);
        if (playing)
            PlayingTrackChanged?.Invoke(track.Name);
    }

    void PreviousTrack(object sender, RoutedEventArgs e) => ShowTrack((current + tracks.Length - 1) % tracks.Length);
    void NextTrack(object sender, RoutedEventArgs e) => ShowTrack((current + 1) % tracks.Length);
    void PickTrack(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).Tag is Track track)
            ShowTrack(Array.IndexOf(tracks, track));
    }

    void PlayTrack(object sender, RoutedEventArgs e)
    {
        playing = !playing;
        PlayGlyph.Data = (Geometry)FindResource(playing ? "PauseIcon" : "PlayIcon");
        AutomationProperties.SetName(PlayButton, playing ? "Pausar" : "Reproducir");
        PlayingTrackChanged?.Invoke(playing ? tracks[current].Name : null);
    }

    void SeekChanged(object sender, RoutedPropertyChangedEventArgs<double> e) => ShowPosition();

    void ShowPosition()
    {
        if (Remaining is null)
            return;
        Elapsed.Text = TimeSpan.FromSeconds(Seek.Value).ToString(@"mm\:ss");
        Remaining.Text = "−" + TimeSpan.FromSeconds(Seek.Maximum - Seek.Value).ToString(@"mm\:ss");
    }

    void ToggleQueue(object sender, RoutedEventArgs e) =>
        Queue.Visibility = QueueButton.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;

    void VolumeChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (VolumeLabel is null)
            return;
        var muted = e.NewValue == 0;
        VolumeLabel.Text = $"{e.NewValue:0}%";
        VolumeGlyph.Data = (Geometry)FindResource(muted ? "MuteIcon" : "VolumeIcon");
        AutomationProperties.SetName(MuteButton, muted ? "Activar sonido" : "Silenciar");
        if (!muted)
            audibleVolume = e.NewValue;
    }

    void Mute(object sender, RoutedEventArgs e) => Volume.Value = Volume.Value == 0 ? audibleVolume : 0;
}
