using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Cortex.Media;

namespace Cortex.Panels;

public partial class PanelWindow : Window
{
    const double ShadowMargin = 24;
    readonly FrameworkElement?[] views = new FrameworkElement[4];
    readonly RadioButton[] tabs;
    readonly WindowsMediaSessions media;
    readonly SystemVolume systemVolume;
    IslandPreferences preferences;
    Rect workArea;
    bool bottom;
    bool musicPlaying;
    double dockOffset = 74;
    int selected;
    int transition;

    internal PanelWindow(IslandPreferences preferences, WindowsMediaSessions media, SystemVolume systemVolume)
    {
        this.preferences = preferences;
        this.media = media;
        this.systemVolume = systemVolume;
        InitializeComponent();
        tabs = [Music, FocusTab, Notices, Settings];
        ShowTab(0, false);
        SizeChanged += (_, _) => Align();
    }

    internal bool IsOpen { get; private set; }
    internal event Action? Dismissed;
    internal event Action<IslandPreferences>? PreferencesChanged;
    internal event Action<IslandNotice>? NoticeRequested;

    internal void Place(Rect area, bool dockAtBottom, bool volumeOpen = false)
    {
        workArea = area;
        bottom = dockAtBottom;
        dockOffset = volumeOpen ? 135 : 74;
        Width = Math.Min(444, area.Width * .94) + 2 * ShadowMargin;
        MaxHeight = Math.Max(1, area.Height - dockOffset + ShadowMargin);
        MotionRoot.RenderTransformOrigin = new Point(.5, bottom ? 1 : 0);
        Align();
    }

    void Align()
    {
        if (workArea.IsEmpty || workArea.Width == 0)
            return;

        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = bottom ? workArea.Bottom - dockOffset - ActualHeight + ShadowMargin
            : workArea.Top + dockOffset - ShadowMargin;
    }

    internal void OpenAt(Rect area, bool dockAtBottom)
    {
        ++transition;
        IsOpen = true;
        var wasVisible = IsVisible;
        Place(area, dockAtBottom);
        MotionRoot.IsHitTestVisible = true;
        if (!wasVisible)
            Show();
        Activate();
        Focus();
        UpdateClockPreview(DateTime.Now);

        var duration = SystemParameters.ClientAreaAnimation ? 360 : 0;
        Animate(MotionRoot, OpacityProperty, wasVisible ? MotionRoot.Opacity : 0, 1, duration, .19, .83);
        Animate(Unfold, ScaleTransform.ScaleXProperty, wasVisible ? Unfold.ScaleX : .78, 1, duration, .19, .83);
        Animate(Unfold, ScaleTransform.ScaleYProperty, wasVisible ? Unfold.ScaleY : .32, 1, duration, .19, .83);
    }

    internal void Dismiss(bool animate = true)
    {
        if (!IsOpen)
        {
            if (!animate && IsVisible)
            {
                ++transition;
                Hide();
            }
            return;
        }

        var current = ++transition;
        IsOpen = false;
        MotionRoot.IsHitTestVisible = false;
        Dismissed?.Invoke();
        if (!animate || !SystemParameters.ClientAreaAnimation)
        {
            Hide();
            return;
        }

        Animate(Unfold, ScaleTransform.ScaleXProperty, Unfold.ScaleX, .95, 160, .3, 0);
        Animate(Unfold, ScaleTransform.ScaleYProperty, Unfold.ScaleY, .84, 160, .3, 0);
        Animate(MotionRoot, OpacityProperty, MotionRoot.Opacity, 0, 160, .3, 0, () =>
        {
            if (current == transition)
                Hide();
        });
    }

    void HandleKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape || Keyboard.FocusedElement is ComboBox { IsDropDownOpen: true })
            return;
        e.Handled = true;
        Dismiss();
    }

    void CheckSurface(object sender, MouseButtonEventArgs e)
    {
        if (!ContainsSurfacePoint(e.GetPosition(Surface)))
            Dismiss();
    }

    internal bool ContainsScreenPoint(Point screenPoint) => ContainsSurfacePoint(Surface.PointFromScreen(screenPoint));

    bool ContainsSurfacePoint(Point point) =>
        new RectangleGeometry(new Rect(Surface.RenderSize), 28, 28).FillContains(point);

    void SelectTab(object sender, RoutedEventArgs e)
    {
        var index = Array.IndexOf(tabs, sender);
        if (index >= 0 && index != selected)
            ShowTab(index, true);
    }

    void ShowTab(int index, bool animate)
    {
        selected = index;
        tabs[index].IsChecked = true;
        Page.Content = views[index] ??= index switch
        {
            0 => new MusicView(media, systemVolume),
            1 => new FocusView(),
            2 => CreateNotices(),
            _ => CreateSettings()
        };
        if (index == 0)
            ApplyTone(MusicView.Tone);
        else
            ApplyTone(Color.FromRgb(173, 248, 216));
        MusicGlow.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
        PageScroll.ScrollToTop();
        UpdateClockPreview(DateTime.Now);
        MoveMarker(animate);
        var duration = animate && SystemParameters.ClientAreaAnimation ? 230 : 0;
        Animate(Page, OpacityProperty, 0, 1, duration, .2, .8);
        Animate(PageOffset, TranslateTransform.YProperty, 5, 0, duration, .2, .8);
    }

    internal void ShowMedia(MediaSessionState current)
    {
        if (views[0] is MusicView music)
            music.ShowMedia(current);
    }

    internal void ShowVolume(VolumeState? current)
    {
        if (views[0] is MusicView music)
            music.ShowVolume(current);
    }

    NoticesView CreateNotices()
    {
        var notices = new NoticesView();
        notices.NoticeRequested += notice => NoticeRequested?.Invoke(notice);
        return notices;
    }

    SettingsView CreateSettings()
    {
        var settings = new SettingsView(preferences);
        settings.ShowPlaybackIndicator(musicPlaying);
        settings.PreferencesChanged += value => PreferencesChanged?.Invoke(value);
        return settings;
    }

    internal void ShowPlaybackIndicator(bool playing)
    {
        musicPlaying = playing;
        if (views[3] is SettingsView settings)
            settings.ShowPlaybackIndicator(playing);
    }

    internal void ShowPreferences(IslandPreferences updated, DateTime now)
    {
        preferences = updated;
        if (views[3] is SettingsView settings)
            settings.ShowPreferences(updated);
        UpdateClockPreview(now);
    }

    internal void UpdateClockPreview(DateTime now)
    {
        if (IsOpen && selected == 3 && views[3] is SettingsView settings)
            settings.ShowClockPreview(now);
    }

    void ApplyTone(Color tone)
    {
        var accent = new SolidColorBrush(tone);
        accent.Freeze();
        Resources["PanelAccent"] = accent;
        tone.A = 48;
        MusicTint.Color = tone;
    }

    void TrackSizeChanged(object sender, SizeChangedEventArgs e) => MoveMarker(false);

    void MoveMarker(bool animate)
    {
        TabMarker.Width = TabTrack.ActualWidth / 4;
        var duration = animate && SystemParameters.ClientAreaAnimation ? 250 : 0;
        Animate(MarkerOffset, TranslateTransform.XProperty, MarkerOffset.X,
            selected * TabMarker.Width, duration, .2, .75);
    }

    static void Animate(IAnimatable target, DependencyProperty property, double from, double to,
        int milliseconds, double x, double y, Action? completed = null)
    {
        target.BeginAnimation(property, null);
        ((DependencyObject)target).SetValue(property, to);
        if (milliseconds == 0)
            return;
        var animation = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
        animation.KeyFrames.Add(new LinearDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        animation.KeyFrames.Add(new SplineDoubleKeyFrame(to,
            KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(milliseconds)), new KeySpline(x, y, .25, 1)));
        if (completed is not null)
            animation.Completed += (_, _) => completed();
        target.BeginAnimation(property, animation);
    }
}
