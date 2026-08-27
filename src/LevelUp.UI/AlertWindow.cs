using System.Media;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using LevelUp.Domain;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using Cursors = System.Windows.Input.Cursors;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using VerticalAlignment = System.Windows.VerticalAlignment;

namespace LevelUp.UI;

public sealed class AlertWindow : Window
{
    public bool SnoozeRequested { get; private set; }

    public AlertWindow(PlanTask task, ActivityDefinition? activity, string motivation, ImageSource? icon)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        WindowState = WindowState.Maximized;
        Topmost = true;
        ShowInTaskbar = false;

        var accent = (SolidColorBrush)new BrushConverter().ConvertFrom(activity?.Color ?? "#72E2B8")!;

        var overlay = new System.Windows.Controls.Grid
        {
            Background = new SolidColorBrush(Color.FromArgb(170, 0, 0, 0))
        };

        var card = new System.Windows.Controls.Border
        {
            Width = 520,
            Background = new SolidColorBrush(Color.FromRgb(14, 19, 32)),
            BorderBrush = accent,
            BorderThickness = new Thickness(3),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(24),
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Effect = new System.Windows.Media.Effects.DropShadowEffect
            {
                Color = accent.Color,
                BlurRadius = 28,
                ShadowDepth = 0,
                Opacity = 0.8
            }
        };

        var stack = new System.Windows.Controls.StackPanel { HorizontalAlignment = HorizontalAlignment.Center };

        if (icon is not null)
        {
            stack.Children.Add(new System.Windows.Controls.Image
            {
                Source = icon,
                Width = 64,
                Height = 64,
                Margin = new Thickness(0, 0, 0, 12)
            });
        }

        stack.Children.Add(new System.Windows.Controls.TextBlock
        {
            Text = "QUEST START",
            Foreground = accent,
            FontSize = 12,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = HorizontalAlignment.Center
        });
        stack.Children.Add(new System.Windows.Controls.TextBlock
        {
            Text = task.Title,
            Foreground = Brushes.White,
            FontSize = 26,
            FontWeight = FontWeights.Bold,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 8, 0, 8)
        });
        stack.Children.Add(new System.Windows.Controls.TextBlock
        {
            Text = motivation,
            Foreground = new SolidColorBrush(Color.FromRgb(148, 160, 189)),
            FontSize = 14,
            TextWrapping = TextWrapping.Wrap,
            TextAlignment = TextAlignment.Center,
            Margin = new Thickness(0, 0, 0, 18)
        });

        var buttons = new System.Windows.Controls.StackPanel
        {
            Orientation = System.Windows.Controls.Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Center
        };

        var start = CreateButton("Почати зараз", accent, () => { DialogResult = true; Close(); });
        var snooze = CreateButton(" +5 хв", new SolidColorBrush(Color.FromRgb(38, 52, 76)), () =>
        {
            SnoozeRequested = true;
            DialogResult = false;
            Close();
        });

        buttons.Children.Add(start);
        buttons.Children.Add(snooze);
        stack.Children.Add(buttons);
        card.Child = stack;
        overlay.Children.Add(card);
        Content = overlay;

        KeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) { DialogResult = false; Close(); }
        };

        try { SystemSounds.Exclamation.Play(); } catch { /* ignore */ }
    }

    private static System.Windows.Controls.Button CreateButton(string text, Brush background, Action click)
    {
        var button = new System.Windows.Controls.Button
        {
            Content = text,
            Background = background,
            Foreground = Brushes.White,
            BorderThickness = new Thickness(0),
            Padding = new Thickness(18, 10, 18, 10),
            Margin = new Thickness(6, 0, 6, 0),
            Cursor = Cursors.Hand,
            FontWeight = FontWeights.SemiBold
        };
        button.Click += (_, _) => click();
        return button;
    }
}
