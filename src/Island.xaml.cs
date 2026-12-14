using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Cortex.Panels;

namespace Cortex;

public partial class Island : Window
{
    const string Profile = "M22,0 C15,0 14,3 11,3 Q7,5 6,9 Q10,8 13,11 C-1,8 -4,24 5,26 C6,16 15,12 27,19 C38,25 42,10 31,10 C23,10 19,7 22,0 Z M28,22 C18,16 9,17 8,25 Q7,30 14,30 Q15,34 21,35 C17,27 23,23 28,22 Z M44,0 L27,0 C22,0 22,8 31,8 C45,8 43,24 32,24 C21,24 20,36 28,36 ";
    const uint SpiGetWorkArea = 0x0030;
    const double WakeWidth = 300;
    const double EdgeDepth = 20;
    const double DockWakeWidth = 260;
    const double DockWakeDepth = 30;
    const double HoverMargin = 4;
    readonly DispatcherTimer minute = new();
    readonly DispatcherTimer collapse = new() { Interval = TimeSpan.FromMilliseconds(180) };
    readonly DispatcherTimer edgeDwell = new() { Interval = TimeSpan.FromMilliseconds(200) };
    readonly DispatcherTimer noticeExpiry = new() { Interval = TimeSpan.FromMilliseconds(3500) };
    readonly FullscreenMonitor fullscreen;
    readonly DesktopPointerMonitor pointer;
    IslandPreferences preferences = IslandPreferences.Load();
    Rect fullscreenBounds = Rect.Empty;
    Point? dockPosition;
    bool expanded;
    bool hiding;
    bool closing;
    bool revealedFromTray;
    PanelWindow? panel;
    string? playingTrack;
    IslandNotice? notice;

    bool ShouldHide => preferences.VisibilityMode == IslandVisibility.Automatic ||
        (preferences.VisibilityMode == IslandVisibility.Smart && !fullscreenBounds.IsEmpty);

    internal bool HiddenInTray { get; private set; }

    public Island()
    {
        InitializeComponent();
        fullscreen = new FullscreenMonitor(Dispatcher, ChangeFullscreen);
        pointer = new DesktopPointerMonitor(Dispatcher, DismissOnOutsideClick, EdgeChanged, HoverChanged);
        InitializeAudio();
        UpdateStatusLamp();
        Position();
        SourceInitialized += (_, _) =>
        {
            ((HwndSource)PresentationSource.FromVisual(this)!).AddHook(OnDesktopMessage);
            Dispatcher.InvokeAsync(() =>
            {
                if (closing)
                    return;
                fullscreen.Start();
                StartAudio();
                if (ShouldHide && IsVisible)
                    ScheduleCollapse();
            }, DispatcherPriority.ContextIdle);
        };
        DpiChanged += (_, _) => Dispatcher.InvokeAsync(Position, DispatcherPriority.Loaded);
        IsVisibleChanged += (_, _) =>
        {
            UpdateQuickControls();
            WatchPointer();
        };
        Pill.SizeChanged += (_, _) =>
        {
            DrawProfile();
            if (expanded)
                WatchPointer();
        };
        DrawProfile();
        minute.Tick += (_, _) => UpdateClock();
        UpdateClock();
        noticeExpiry.Tick += (_, _) => ClearNotice();
        collapse.Tick += (_, _) =>
        {
            collapse.Stop();
            if (Pill.IsMouseOver || IsOverQuickControls || pointer.IsInHoverArea ||
                Pill.ContextMenu.IsOpen || panel?.IsOpen == true ||
                (ShouldHide && pointer.IsAtEdge))
                return;

            if (!ShouldHide || revealedFromTray)
                ResizeIsland(false);
            else
            {
                hiding = true;
                ResizeIsland(false, completed: FinishHiding);
            }
        };
        edgeDwell.Tick += (_, _) =>
        {
            edgeDwell.Stop();
            if (!closing && !HiddenInTray && ShouldHide && !IsVisible && pointer.IsAtEdge)
            {
                ResizeIsland(true, animateWidth: false);
                Show();
                UpdateClock();
                WatchPointer();
            }
        };
        Closing += (_, _) =>
        {
            closing = true;
            minute.Stop();
            collapse.Stop();
            edgeDwell.Stop();
            noticeExpiry.Stop();
            fullscreen.Stop();
            pointer.Stop();
            CloseQuickControls();
            panel?.Dismiss(animate: false);
        };
        Closed += (_, _) => StopAudio();
    }

    void DrawProfile()
    {
        var x = (Pill.Width - 18).ToString(CultureInfo.InvariantCulture);
        Shell.Data = Geometry.Parse(Profile + $" L{x},36 A18,18 0 0 0 {x},0 Z");
    }

    void UpdateClock()
    {
        var now = DateTime.Now;
        RenderContent(now);
        panel?.UpdateClockPreview(now);
        minute.Interval = TimeSpan.FromMilliseconds(60010 - now.Second * 1000 - now.Millisecond);
        minute.Start();
    }

    void RenderContent(DateTime now)
    {
        if (hiding)
            return;
        var (prefix, main) = IslandDisplay.Format(now, preferences, expanded, playingTrack, notice);
        DateLabel.Text = prefix;
        TimeLabel.Text = main;
    }

    void ResizeIsland(bool open, bool animateWidth = true, Action? completed = null)
    {
        if (open == expanded && completed is null)
            return;
        var wasExpanded = expanded;
        expanded = open;
        UpdateQuickControls();
        TimeLabel.FontSize = open ? 12 : 13;
        double from = Pill.Width, to = open ? 342 : 220;
        Pill.BeginAnimation(WidthProperty, null);
        Pill.Width = to;
        if (SystemParameters.ClientAreaAnimation)
        {
            if (animateWidth && from != to)
            {
                var motion = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
                motion.KeyFrames.Add(new LinearDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
                motion.KeyFrames.Add(new SplineDoubleKeyFrame(to, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(400)), new KeySpline(.25,.1,.25,1)));
                if (completed is not null)
                {
                    var onComplete = completed;
                    motion.Completed += (_, _) => onComplete();
                    completed = null;
                }
                Pill.BeginAnimation(WidthProperty, motion);
            }
            if (open && !wasExpanded)
                PlayBrainPulse();
        }
        if (!open)
        {
            BrainPulse.BeginAnimation(OpacityProperty, null);
            BrainPulse.BeginAnimation(System.Windows.Shapes.Shape.StrokeDashOffsetProperty, null);
        }
        RenderContent(DateTime.Now);
        WatchPointer();
        completed?.Invoke();
    }

    void PlayBrainPulse()
    {
        // WPF expresa el desplazamiento del trazo en múltiplos de su grosor.
        var duration = TimeSpan.FromMilliseconds(1800);
        var sweep = new DoubleAnimation(7 / BrainPulse.StrokeThickness, -90 / BrainPulse.StrokeThickness, duration)
        {
            FillBehavior = FillBehavior.Stop
        };
        BrainPulse.BeginAnimation(System.Windows.Shapes.Shape.StrokeDashOffsetProperty, sweep);
        var fade = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
        fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.Zero)));
        fade.KeyFrames.Add(new DiscreteDoubleKeyFrame(1, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(1530))));
        fade.KeyFrames.Add(new LinearDoubleKeyFrame(0, KeyTime.FromTimeSpan(duration)));
        BrainPulse.BeginAnimation(OpacityProperty, fade);
    }

    void Position()
    {
        if (closing)
            return;
        var bottom = preferences.DockedAtBottom;
        var area = GetWorkArea();
        var position = new Point(area.Left + (area.Width - Width) / 2,
            bottom ? area.Bottom - Height - 16 : area.Top + 16);
        // La posición nativa puede quedar redondeada al píxel.
        if (dockPosition != position)
        {
            CloseQuickControls();
            dockPosition = position;
            Left = position.X;
            Top = position.Y;
        }
        ArrangeQuickControls(bottom);
        UpdateQuickControls();
        if (panel?.IsVisible == true)
            panel.Place(area, bottom);
        WatchPointer();
    }

    Rect GetWorkArea()
    {
        // Convierte el área de trabajo física con la escala actual de la ventana.
        if (PresentationSource.FromVisual(this)?.CompositionTarget is { } target)
        {
            var fromDevice = target.TransformFromDevice;
            if (ShouldHide && !fullscreenBounds.IsEmpty)
                return new Rect(fromDevice.Transform(fullscreenBounds.TopLeft), fromDevice.Transform(fullscreenBounds.BottomRight));
            if (SystemParametersInfo(SpiGetWorkArea, 0, out var pixels, 0))
                return new Rect(fromDevice.Transform(new Point(pixels.Left, pixels.Top)),
                    fromDevice.Transform(new Point(pixels.Right, pixels.Bottom)));
        }
        return SystemParameters.WorkArea;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    static extern bool SystemParametersInfo(uint action, uint parameter, out NativeRect value, uint flags);

    nint OnDesktopMessage(nint window, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == 0x007E || (message == 0x001A && wParam == 0x002F))
        {
            fullscreen.ScheduleRefresh();
            Dispatcher.InvokeAsync(Position, DispatcherPriority.Loaded);
        }
        return 0;
    }

    void ChangeFullscreen(Rect bounds)
    {
        var wasFullscreen = !fullscreenBounds.IsEmpty;
        fullscreenBounds = bounds;
        edgeDwell.Stop();
        if (HiddenInTray)
            return;
        if (ShouldHide && !revealedFromTray && !bounds.IsEmpty && !wasFullscreen)
        {
            panel?.Dismiss(animate: false);
            Pill.ContextMenu.IsOpen = false;
            hiding = true;
            FinishHiding();
        }

        Position();
        if (!ShouldHide)
            RestoreVisibleIsland();
        else if (IsVisible)
            ScheduleCollapse();
    }

    void RestoreVisibleIsland()
    {
        hiding = false;
        if (!IsVisible)
        {
            Show();
            UpdateClock();
        }
        else
        {
            RenderContent(DateTime.Now);
            ScheduleCollapse();
        }
    }

    void FinishHiding()
    {
        if (closing || !hiding || !ShouldHide)
            return;
        HideIsland();
    }

    internal void HideInTray()
    {
        if (closing || HiddenInTray)
            return;
        HiddenInTray = true;
        revealedFromTray = false;
        Pill.ContextMenu.IsOpen = false;
        panel?.Dismiss(animate: false);
        HideIsland();
    }

    internal void ShowFromTray()
    {
        if (closing)
            return;
        HiddenInTray = false;
        // Una solicitud explícita deja la isla a la vista hasta que se use.
        revealedFromTray = ShouldHide;
        edgeDwell.Stop();
        if (ShouldHide)
            collapse.Stop();
        RestoreVisibleIsland();
        Position();
    }

    void HideIsland()
    {
        hiding = false;
        collapse.Stop();
        edgeDwell.Stop();
        minute.Stop();
        CloseQuickControls();
        Hide();
        ClearNotice();
        ResizeIsland(false, animateWidth: false);
        Pill.BeginAnimation(WidthProperty, null);
        WatchPointer();
    }

    void WatchPointer()
    {
        if (closing)
            return;
        if (HiddenInTray)
        {
            pointer.Stop();
            return;
        }
        var edge = Rect.Empty;
        var dock = Rect.Empty;
        if (ShouldHide && PresentationSource.FromVisual(this)?.CompositionTarget is { } target)
        {
            var screen = fullscreenBounds.IsEmpty ? FullscreenMonitor.GetPrimaryBounds() : fullscreenBounds;
            if (!screen.IsEmpty)
            {
                var dpi = VisualTreeHelper.GetDpi(this);
                var width = Math.Min(screen.Width * .65, (IsVisible ? Width : WakeWidth) * dpi.DpiScaleX);
                var depth = EdgeDepth * dpi.DpiScaleY;
                var bottom = preferences.DockedAtBottom;
                if (IsVisible && fullscreenBounds.IsEmpty)
                {
                    // El paso al anclaje atraviesa la barra de tareas sin capturar sus clics.
                    var workArea = GetWorkArea();
                    var dockY = target.TransformToDevice.Transform(bottom ? workArea.BottomLeft : workArea.TopLeft).Y;
                    depth += Math.Max(0, bottom ? screen.Bottom - dockY : dockY - screen.Top);
                }
                var left = screen.Left + (screen.Width - width) / 2;
                edge = new Rect(left, bottom ? screen.Bottom - depth : screen.Top, width, depth);
                if (dockPosition is { } position)
                {
                    // La isla también se puede recuperar al señalar donde aparece.
                    var center = target.TransformToDevice.Transform(new Point(position.X + Width / 2, position.Y + Height / 2));
                    var dockWidth = Math.Min(screen.Width * .65, DockWakeWidth * dpi.DpiScaleX);
                    var dockDepth = DockWakeDepth * dpi.DpiScaleY;
                    dock = new Rect(center.X - dockWidth / 2, center.Y - dockDepth / 2, dockWidth, dockDepth);
                }
            }
        }
        pointer.Watch(edge, dock, panel?.IsOpen == true || VolumeIsOpen, GetKeepOpenAreas());
    }

    Rect[]? GetKeepOpenAreas()
    {
        var island = ScreenBounds(Pill);
        if (!expanded || island.IsEmpty)
            return null;

        var dpi = VisualTreeHelper.GetDpi(this);
        var horizontal = HoverMargin * dpi.DpiScaleX;
        var vertical = HoverMargin * dpi.DpiScaleY;
        island = new Rect(island.X - horizontal, island.Y - (preferences.DockedAtBottom ? vertical : 0),
            island.Width + 2 * horizontal, island.Height + vertical);
        var controls = ScreenBounds(QuickBar);
        if (controls.IsEmpty)
            return [island];

        // La holgura entre ambas filas conserva el hover y deja pasar los clics.
        controls.Inflate(horizontal, vertical);
        var volume = ScreenBounds(VolumeTray);
        if (volume.IsEmpty)
            return [island, controls];

        volume.Inflate(horizontal, vertical);
        return [island, controls, volume];
    }

    static Rect ScreenBounds(FrameworkElement element) =>
        element.IsVisible && PresentationSource.FromVisual(element) is not null
            ? new Rect(element.PointToScreen(new Point()),
                element.PointToScreen(new Point(element.ActualWidth, element.ActualHeight)))
            : Rect.Empty;

    void HoverChanged(bool inside)
    {
        if (!expanded || closing || inside != pointer.IsInHoverArea)
            return;
        if (inside)
            collapse.Stop();
        else
            ScheduleCollapse();
    }

    void EdgeChanged(bool inside)
    {
        if (closing || HiddenInTray || !ShouldHide)
            return;
        if (!inside)
        {
            edgeDwell.Stop();
            if (IsVisible)
                ScheduleCollapse();
        }
        else if (IsVisible)
        {
            collapse.Stop();
            if (hiding)
            {
                hiding = false;
                ResizeIsland(true);
            }
        }
        else
            edgeDwell.Start();
    }

    void Expand(object sender, MouseEventArgs e)
    {
        if (!IsVisible)
            return;
        revealedFromTray = false;
        collapse.Stop();
        hiding = false;
        ResizeIsland(true);
    }
    void Leave(object sender, MouseEventArgs e) => ScheduleCollapse();
    void MenuOpened(object sender, RoutedEventArgs e)
    {
        collapse.Stop();
        ResizeIsland(true);
        UpdateQuickControls();
    }

    void MenuClosed(object sender, RoutedEventArgs e)
    {
        UpdateQuickControls();
        ScheduleCollapse();
    }

    void ScheduleCollapse()
    {
        if (!closing && !HiddenInTray && !Pill.ContextMenu.IsOpen && panel?.IsOpen != true)
            collapse.Start();
    }

    void TogglePanel(object sender, MouseButtonEventArgs e)
    {
        if (closing || !Pill.IsMouseOver || draggingVolume)
            return;
        e.Handled = true;
        if (panel?.IsOpen == true)
        {
            panel.Dismiss();
            return;
        }

        if (panel is null)
        {
            panel = new PanelWindow(preferences, media, systemVolume) { Owner = this };
            panel.ShowPlaybackIndicator(playbackIndicator);
            panel.Dismissed += PanelDismissed;
            panel.IsVisibleChanged += (_, _) => UpdateQuickControls();
            panel.Deactivated += (_, _) => Dispatcher.InvokeAsync(() =>
            {
                if (!pointer.IsListening && !IsActive && panel is { IsActive: false } inactive)
                    inactive.Dismiss();
            }, DispatcherPriority.ContextIdle);
            panel.PreferencesChanged += ChangePreferences;
            panel.NoticeRequested += ShowNotice;
            panel.Closed += (_, _) => { panel = null; PanelDismissed(); };
        }

        collapse.Stop();
        ResizeIsland(true);
        CloseQuickControls();
        panel.OpenAt(GetWorkArea(), preferences.DockedAtBottom);
        WatchPointer();
    }

    void PanelDismissed()
    {
        WatchPointer();
        ScheduleCollapse();
    }

    void DismissOnOutsideClick(Point screenPoint, nint targetWindow)
    {
        if (VolumeIsOpen && !draggingVolume && !ContainsScreenPoint(QuickBar, screenPoint) &&
            !ContainsScreenPoint(VolumeTray, screenPoint))
        {
            CloseVolumeTray();
            ScheduleCollapse();
        }
        if (panel?.IsOpen != true)
            return;

        var islandHandle = new WindowInteropHelper(this).Handle;
        var panelHandle = new WindowInteropHelper(panel).Handle;
        // El panel inferior puede desplazarse al cambiar de pestaña después de pulsar.
        if (targetWindow == panelHandle || DesktopPointerMonitor.IsOwnedPopup(targetWindow, islandHandle)
            || new Rect(Pill.RenderSize).Contains(Pill.PointFromScreen(screenPoint))
            || panel.ContainsScreenPoint(screenPoint))
            return;

        panel.Dismiss();
    }

    static bool ContainsScreenPoint(FrameworkElement element, Point point) =>
        element.IsVisible && PresentationSource.FromVisual(element) is not null &&
        new Rect(element.RenderSize).Contains(element.PointFromScreen(point));

    void HandlePanelKey(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Escape)
            return;
        if (VolumeIsOpen)
        {
            CloseVolumeTray();
            e.Handled = true;
        }
        else if (panel?.IsOpen == true)
        {
            e.Handled = true;
            panel.Dismiss();
        }
    }

    void ShowNotice(IslandNotice message)
    {
        if (!preferences.ShowNotices || !IsVisible)
            return;

        notice = message;
        UpdateQuickControls();
        noticeExpiry.Stop();
        noticeExpiry.Start();
        RenderContent(DateTime.Now);
    }

    void ClearNotice()
    {
        noticeExpiry.Stop();
        notice = null;
        UpdateQuickControls();
        if (IsVisible)
            RenderContent(DateTime.Now);
    }

    void ChangePreferences(IslandPreferences updated)
    {
        if (updated == preferences)
            return;

        var moved = updated.DockedAtBottom != preferences.DockedAtBottom;
        var visibilityChanged = updated.VisibilityMode != preferences.VisibilityMode;
        preferences = updated;
        if (!preferences.ShowNotices && notice is not null)
            ClearNotice();
        if (moved || visibilityChanged)
            Position();
        if (visibilityChanged)
        {
            revealedFromTray = false;
            edgeDwell.Stop();
            if (ShouldHide)
                ScheduleCollapse();
            else
                RestoreVisibleIsland();
        }
        UpdateStatusLamp();
        var now = DateTime.Now;
        RenderContent(now);
        panel?.ShowPreferences(preferences, now);
        preferences.Save();
    }

    void Up(object sender, RoutedEventArgs e) => ChangePreferences(preferences with { DockedAtBottom = false });
    void Down(object sender, RoutedEventArgs e) => ChangePreferences(preferences with { DockedAtBottom = true });
    void HideFromMenu(object sender, RoutedEventArgs e) => HideInTray();
    void ExitApp(object sender, RoutedEventArgs e) =>
        Dispatcher.InvokeAsync(() => Application.Current.Shutdown(), DispatcherPriority.Normal);
}
