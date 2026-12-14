using System;
using System.Diagnostics;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Cortex.Panels;

public partial class FocusView : UserControl
{
    readonly Stopwatch elapsed = new();
    readonly DispatcherTimer tick = new() { Interval = TimeSpan.FromSeconds(1) };
    TimeSpan duration = TimeSpan.FromMinutes(25);

    public FocusView()
    {
        InitializeComponent();
        tick.Tick += (_, _) => RenderTime();
    }

    void ChangePreset(object sender, RoutedEventArgs e)
    {
        duration = TimeSpan.FromMinutes(int.Parse((string)((RadioButton)sender).Tag, CultureInfo.InvariantCulture));
        Reset(sender, e);
    }

    void Reset(object sender, RoutedEventArgs e)
    {
        elapsed.Reset();
        RenderTime();
    }

    void StartOrPause(object sender, RoutedEventArgs e)
    {
        if (elapsed.IsRunning)
            elapsed.Stop();
        else
        {
            if (elapsed.Elapsed >= duration)
                elapsed.Reset();
            elapsed.Start();
        }
        RenderTime();
    }

    void VisibilityChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (IsVisible)
            RenderTime();
        else
            tick.Stop();
    }

    void RenderTime()
    {
        var remaining = Math.Max(0, Math.Ceiling((duration - elapsed.Elapsed).TotalSeconds));
        if (remaining == 0)
            elapsed.Stop();
        tick.IsEnabled = IsVisible && elapsed.IsRunning;
        StartButton.Content = elapsed.IsRunning ? "Pausar" : remaining == 0 || remaining == duration.TotalSeconds ? "Iniciar" : "Continuar";
        Counter.Text = TimeSpan.FromSeconds(remaining).ToString(@"mm\:ss", CultureInfo.InvariantCulture);

        var fraction = remaining / duration.TotalSeconds;
        FullRing.Visibility = fraction >= 1 ? Visibility.Visible : Visibility.Collapsed;
        Ring.Data = fraction is > 0 and < 1 ? ProgressArc(fraction) : null;
    }

    static Geometry ProgressArc(double fraction)
    {
        const double center = 91;
        const double radius = 88.5;
        var angle = 2 * Math.PI * fraction;
        var geometry = new StreamGeometry();
        using (var drawing = geometry.Open())
        {
            drawing.BeginFigure(new Point(center, center - radius), false, false);
            drawing.ArcTo(new Point(center + radius * Math.Sin(angle), center - radius * Math.Cos(angle)),
                new Size(radius, radius), 0, fraction > .5, SweepDirection.Clockwise, true, false);
        }
        geometry.Freeze();
        return geometry;
    }
}
