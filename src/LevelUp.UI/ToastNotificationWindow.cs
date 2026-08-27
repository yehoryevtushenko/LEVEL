using System.Windows;
using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;

namespace LevelUp.UI;

public sealed class ToastNotificationWindow : Window
{
    public ToastNotificationWindow(string title, string message, Brush accent)
    {
        Width = 340;
        Height = 92;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ShowInTaskbar = false;
        Topmost = true;
        ResizeMode = ResizeMode.NoResize;

        var card = new System.Windows.Controls.Border
        {
            Background = new SolidColorBrush(Color.FromArgb(230, 23, 28, 44)),
            BorderBrush = accent,
            BorderThickness = new Thickness(2),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 8, 12, 8),
            Child = new System.Windows.Controls.StackPanel
            {
                Children =
                {
                    new System.Windows.Controls.TextBlock
                    {
                        Text = title,
                        Foreground = Brushes.White,
                        FontWeight = FontWeights.SemiBold,
                        FontSize = 13
                    },
                    new System.Windows.Controls.TextBlock
                    {
                        Text = message,
                        Foreground = new SolidColorBrush(Color.FromRgb(148, 160, 189)),
                        FontSize = 11,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 4, 0, 0)
                    }
                }
            }
        };

        Content = card;
    }

    public void ShowBottomRight()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Right - Width - 16;
        Top = area.Bottom - Height - 16;
        Show();
    }
}
