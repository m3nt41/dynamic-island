using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Cortex.Panels;

public partial class NoticesView : UserControl
{
    sealed record Notice(string Title, string Description, string Time, Geometry Icon, Brush Accent, Brush Tint);
    internal event Action<IslandNotice>? NoticeRequested;

    public NoticesView()
    {
        InitializeComponent();
        History.ItemsSource = new[]
        {
            Demo("Batería baja · 15 %", "Conecta el cargador", "18:12",
                "M2 6h17v12H2zM22 10v4M6 10v4", Color.FromRgb(255, 196, 141)),
            Demo("Auriculares conectados", "Bluetooth · 82 % de batería", "18:09",
                "M3 14v-2a9 9 0 0 1 18 0v2M3 13h5v7H5q-2 0-2-2zM21 13h-5v7h3q2 0 2-2z", Color.FromRgb(143, 202, 255)),
            Demo("Luna", "¿Nos vemos a las ocho?", "18:05",
                "M4 4h16v13H9l-5 4zM8 9h8M8 13h5", Color.FromRgb(150, 234, 204))
        };
    }

    static Notice Demo(string title, string description, string time, string icon, Color color) =>
        new(title, description, time, Geometry.Parse(icon), new SolidColorBrush(color),
            new SolidColorBrush(Color.FromArgb(28, color.R, color.G, color.B)));

    void PreviewNotice(object sender, RoutedEventArgs e)
    {
        if (((Button)sender).DataContext is Notice notice)
            NoticeRequested?.Invoke(new IslandNotice(notice.Title, notice.Description));
    }

    void Clear(object sender, RoutedEventArgs e)
    {
        History.ItemsSource = null;
        ClearButton.Visibility = Visibility.Collapsed;
        Empty.Visibility = Visibility.Visible;
    }
}
