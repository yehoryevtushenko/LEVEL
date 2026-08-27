using System.ComponentModel;
using System.Drawing;
using System.Windows;
using System.Windows.Forms;

namespace LevelUp.UI;

public sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _icon;
    private readonly Window _window;
    private readonly Action _onExit;

    public TrayService(Window window, Action showWindow, Action onExit)
    {
        _window = window;
        _onExit = onExit;
        _icon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Visible = true,
            Text = "Level Up"
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add("Відкрити", null, (_, _) => showWindow());
        menu.Items.Add("Вихід", null, (_, _) => Exit());
        _icon.ContextMenuStrip = menu;
        _icon.DoubleClick += (_, _) => showWindow();
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }

    public void HideToTray()
    {
        _window.Hide();
        _icon.ShowBalloonTip(1500, "Level Up", "Додаток згорнуто в трей.", ToolTipIcon.Info);
    }

    public void DisposeBeforeExit()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }

    public void HandleClosing(CancelEventArgs e, bool minimizeToTray)
    {
        if (!minimizeToTray)
            return;

        e.Cancel = true;
        HideToTray();
    }

    private void Exit()
    {
        Dispose();
        _onExit();
        System.Windows.Application.Current.Shutdown();
    }
}
