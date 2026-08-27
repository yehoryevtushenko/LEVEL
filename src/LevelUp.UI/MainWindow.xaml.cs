using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Shell;

namespace LevelUp.UI;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm = new();
    private TrayService? _tray;
    private NotificationScheduler? _notifications;
    private bool _forceExit;
    private bool _isCustomMaximized;
    private Rect _restoreBounds;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _vm;
        Loaded += OnLoadedAsync;
        Closing += OnClosing;
        SourceInitialized += OnSourceInitialized;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        WindowChrome.SetWindowChrome(this, new WindowChrome
        {
            CaptionHeight = 0,
            CornerRadius = new CornerRadius(0),
            GlassFrameThickness = new Thickness(0),
            ResizeBorderThickness = new Thickness(6)
        });

        if (PresentationSource.FromVisual(this) is HwndSource source)
            source.AddHook(WndProc);
    }

    private async void OnLoadedAsync(object sender, RoutedEventArgs e)
    {
        await _vm.InitializeAsync();
        HideLegacyColorEditor(this);
        UpdateMaximizeButton();

        _tray = new TrayService(this, ShowFromTray, () => _notifications?.Dispose());
        _notifications = new NotificationScheduler(() => _vm.Planner);
        _notifications.Start();
    }

    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_forceExit)
            return;

        _tray?.HandleClosing(e, _vm.App.MinimizeToTray);
    }

    private void ShowFromTray()
    {
        Show();
        if (_isCustomMaximized)
            ApplyWorkAreaBounds();
        else
            WindowState = WindowState.Normal;

        Activate();
    }

    private void DragRegion_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
            ToggleMaximize();
        else if (e.ChangedButton == MouseButton.Left)
            DragMove();
    }

    private void MinimizeWindowButton_Click(object sender, RoutedEventArgs e) =>
        WindowState = WindowState.Minimized;

    private void MaximizeWindowButton_Click(object sender, RoutedEventArgs e) =>
        ToggleMaximize();

    private void TrayWindowButton_Click(object sender, RoutedEventArgs e) =>
        _tray?.HideToTray();

    private void CloseWindowButton_Click(object sender, RoutedEventArgs e)
    {
        _forceExit = true;
        _tray?.DisposeBeforeExit();
        System.Windows.Application.Current.Shutdown();
    }

    private void ToggleMaximize()
    {
        if (_isCustomMaximized)
        {
            Left = _restoreBounds.Left;
            Top = _restoreBounds.Top;
            Width = _restoreBounds.Width;
            Height = _restoreBounds.Height;
            _isCustomMaximized = false;
        }
        else
        {
            _restoreBounds = new Rect(Left, Top, Width, Height);
            ApplyWorkAreaBounds();
            _isCustomMaximized = true;
        }

        UpdateMaximizeButton();
    }

    private void ApplyWorkAreaBounds()
    {
        var area = SystemParameters.WorkArea;
        Left = area.Left;
        Top = area.Top;
        Width = area.Width;
        Height = area.Height;
    }

    private void UpdateMaximizeButton()
    {
        if (MaximizeWindowButton is null)
            return;

        MaximizeWindowButton.Content = _isCustomMaximized ? "⧉" : "□";
        MaximizeWindowButton.ToolTip = _isCustomMaximized
            ? "Відновити розмір вікна"
            : "Розгорнути на весь екран";
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int wmNcHitTest = 0x0084;
        if (msg != wmNcHitTest || _isCustomMaximized)
            return IntPtr.Zero;

        handled = true;
        var screenPoint = new System.Windows.Point(
            (short)(lParam.ToInt64() & 0xFFFF),
            (short)((lParam.ToInt64() >> 16) & 0xFFFF));
        var point = PointFromScreen(screenPoint);
        const int border = 6;

        if (point.X < border && point.Y < border)
            return new IntPtr(HtTopLeft);
        if (point.X >= ActualWidth - border && point.Y < border)
            return new IntPtr(HtTopRight);
        if (point.X < border && point.Y >= ActualHeight - border)
            return new IntPtr(HtBottomLeft);
        if (point.X >= ActualWidth - border && point.Y >= ActualHeight - border)
            return new IntPtr(HtBottomRight);
        if (point.X < border)
            return new IntPtr(HtLeft);
        if (point.X >= ActualWidth - border)
            return new IntPtr(HtRight);
        if (point.Y < border)
            return new IntPtr(HtTop);
        if (point.Y >= ActualHeight - border)
            return new IntPtr(HtBottom);

        handled = false;
        return IntPtr.Zero;
    }

    private static void HideLegacyColorEditor(DependencyObject item)
    {
        if (item is System.Windows.Controls.TextBox box &&
            box.GetBindingExpression(System.Windows.Controls.TextBox.TextProperty)?.ParentBinding.Path?.Path == "Color")
        {
            box.Visibility = Visibility.Collapsed;
        }

        if (item is System.Windows.Controls.TextBlock text && text.Text == "Колір (HEX)")
            text.Visibility = Visibility.Collapsed;

        for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(item); i++)
            HideLegacyColorEditor(System.Windows.Media.VisualTreeHelper.GetChild(item, i));
    }

    private const int HtLeft = 10;
    private const int HtRight = 11;
    private const int HtTop = 12;
    private const int HtTopLeft = 13;
    private const int HtTopRight = 14;
    private const int HtBottom = 15;
    private const int HtBottomLeft = 16;
    private const int HtBottomRight = 17;
}
