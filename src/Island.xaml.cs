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
    readonly DispatcherTimer minute = new();
    readonly DispatcherTimer collapse = new() { Interval = TimeSpan.FromMilliseconds(180) };
    IslandPreferences preferences = IslandPreferences.Load();
    bool expanded;
    PanelWindow? panel;
    OutsideClickMonitor? outsideClicks;

    public Island()
    {
        InitializeComponent();
        Position();
        DpiChanged += (_, _) => Dispatcher.InvokeAsync(Position, DispatcherPriority.Loaded);
        Pill.SizeChanged += (_, _) => DrawProfile();
        DrawProfile();
        minute.Tick += (_, _) => UpdateClock();
        UpdateClock();
        collapse.Tick += (_, _) =>
        {
            collapse.Stop();
            if (!Pill.IsMouseOver && !Pill.ContextMenu.IsOpen && panel?.IsOpen != true)
                ResizeIsland(false);
        };
        Closed += (_, _) => { minute.Stop(); collapse.Stop(); outsideClicks?.Stop(); };
    }

    void DrawProfile()
    {
        var x = (Pill.Width - 18).ToString(CultureInfo.InvariantCulture);
        Shell.Data = Geometry.Parse(Profile + $" L{x},36 A18,18 0 0 0 {x},0 Z");
    }

    void UpdateClock()
    {
        var now = DateTime.Now;
        RenderClock(now);
        panel?.UpdateClockPreview(now);
        minute.Interval = TimeSpan.FromMilliseconds(60010 - now.Second * 1000 - now.Millisecond);
        minute.Start();
    }

    void RenderClock(DateTime now)
    {
        var content = expanded ? preferences.ExpandedContent : preferences.CompactContent;
        var (prefix, main) = IslandClock.Format(now, content);
        DateLabel.Text = prefix;
        TimeLabel.Text = main;
    }

    void ResizeIsland(bool open)
    {
        if (open == expanded) return;
        expanded = open;
        TimeLabel.FontSize = open ? 12 : 13;
        double from = Pill.Width, to = open ? 342 : 220;
        Pill.BeginAnimation(WidthProperty, null);
        Pill.Width = to;
        if (SystemParameters.ClientAreaAnimation)
        {
            var motion = new DoubleAnimationUsingKeyFrames { FillBehavior = FillBehavior.Stop };
            motion.KeyFrames.Add(new LinearDoubleKeyFrame(from, KeyTime.FromTimeSpan(TimeSpan.Zero)));
            motion.KeyFrames.Add(new SplineDoubleKeyFrame(to, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(400)), new KeySpline(.25,.1,.25,1)));
            Pill.BeginAnimation(WidthProperty, motion);
            if (open)
                PlayBrainPulse();
        }
        if (!open)
        {
            BrainPulse.BeginAnimation(OpacityProperty, null);
            BrainPulse.BeginAnimation(System.Windows.Shapes.Shape.StrokeDashOffsetProperty, null);
        }
        RenderClock(DateTime.Now);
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
        var bottom = preferences.DockedAtBottom;
        var area = GetWorkArea();
        Left = area.Left + (area.Width - Width) / 2;
        Top = bottom ? area.Bottom - Height - 16 : area.Top + 16;
        if (panel?.IsVisible == true)
            panel.Place(area, bottom);
    }

    Rect GetWorkArea()
    {
        // Convierte el área de trabajo física con la escala actual de la ventana.
        if (PresentationSource.FromVisual(this)?.CompositionTarget is { } target
            && SystemParametersInfo(SpiGetWorkArea, 0, out var pixels, 0))
        {
            var fromDevice = target.TransformFromDevice;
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

    void Expand(object sender, MouseEventArgs e) { collapse.Stop(); ResizeIsland(true); }
    void Leave(object sender, MouseEventArgs e) => ScheduleCollapse();
    void MenuOpened(object sender, RoutedEventArgs e)
    {
        collapse.Stop();
        ResizeIsland(true);
    }

    void MenuClosed(object sender, RoutedEventArgs e) => ScheduleCollapse();

    void ScheduleCollapse()
    {
        if (!Pill.ContextMenu.IsOpen && panel?.IsOpen != true)
            collapse.Start();
    }

    void TogglePanel(object sender, MouseButtonEventArgs e)
    {
        e.Handled = true;
        if (panel?.IsOpen == true)
        {
            panel.Dismiss();
            return;
        }

        if (panel is null)
        {
            panel = new PanelWindow(preferences) { Owner = this };
            outsideClicks ??= new OutsideClickMonitor(Dispatcher, DismissOnOutsideClick);
            panel.Dismissed += PanelDismissed;
            panel.Deactivated += (_, _) => Dispatcher.InvokeAsync(() =>
            {
                if (outsideClicks?.IsListening != true && !IsActive && panel is { IsActive: false } inactive)
                    inactive.Dismiss();
            }, DispatcherPriority.ContextIdle);
            panel.PreferencesChanged += ChangePreferences;
            panel.Closed += (_, _) => { panel = null; PanelDismissed(); };
        }

        collapse.Stop();
        ResizeIsland(true);
        panel.OpenAt(GetWorkArea(), preferences.DockedAtBottom);
        outsideClicks!.Start();
    }

    void PanelDismissed()
    {
        outsideClicks?.Stop();
        ScheduleCollapse();
    }

    void DismissOnOutsideClick(Point screenPoint)
    {
        if (panel?.IsOpen != true || new Rect(Pill.RenderSize).Contains(Pill.PointFromScreen(screenPoint))
            || panel.ContainsScreenPoint(screenPoint))
            return;

        var islandHandle = new WindowInteropHelper(this).Handle;
        var panelHandle = new WindowInteropHelper(panel).Handle;
        if (!OutsideClickMonitor.IsOwnedPopup(screenPoint, islandHandle, panelHandle))
            panel.Dismiss();
    }

    void HandlePanelKey(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape && panel?.IsOpen == true)
        {
            e.Handled = true;
            panel.Dismiss();
        }
    }

    void ChangePreferences(IslandPreferences updated)
    {
        if (updated == preferences)
            return;

        var moved = updated.DockedAtBottom != preferences.DockedAtBottom;
        preferences = updated;
        if (moved)
            Position();
        var now = DateTime.Now;
        RenderClock(now);
        panel?.ShowPreferences(preferences, now);
        preferences.Save();
    }

    void Up(object sender, RoutedEventArgs e) => ChangePreferences(preferences with { DockedAtBottom = false });
    void Down(object sender, RoutedEventArgs e) => ChangePreferences(preferences with { DockedAtBottom = true });
    void ExitApp(object sender, RoutedEventArgs e) => Close();
}
