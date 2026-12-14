using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows;
using System.Windows.Forms;
using TwitchCategorySwitcher.Models;

namespace TwitchCategorySwitcher.Services;

public sealed class TrayService : IDisposable
{
    private readonly Window window;
    private readonly AppCoordinator state;
    private readonly NotifyIcon icon;
    private readonly Icon trayIcon;
    private bool exitRequested;

    public TrayService(Window window, AppCoordinator state)
    {
        this.window = window;
        this.state = state;
        var menu = new ContextMenuStrip();
        menu.Items.Add("Open", null, (_, _) => ShowWindow());
        menu.Items.Add("Start / stop monitoring", null, (_, _) => ToggleMonitoring());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Exit", null, (_, _) => Exit());
        trayIcon = new Icon(Path.Combine(AppContext.BaseDirectory, "twcategory.ico"));
        icon = new NotifyIcon
        {
            Icon = trayIcon,
            Text = "TwitchCategorySwitcher",
            Visible = true,
            ContextMenuStrip = menu
        };
        icon.DoubleClick += OnDoubleClick;
        window.Closing += OnWindowClosing;
        state.ActivityAdded += OnActivityAdded;
    }

    private void OnDoubleClick(object? sender, EventArgs e) => ShowWindow();

    private void ShowWindow() => System.Windows.Application.Current.Dispatcher.Invoke(() =>
    {
        window.Show();
        window.WindowState = WindowState.Normal;
        window.Activate();
    });

    private void ToggleMonitoring() => System.Windows.Application.Current.Dispatcher.Invoke(() =>
    {
        if (state.IsMonitoring) state.StopMonitoring();
        else state.StartMonitoring();
    });

    private void Exit() => System.Windows.Application.Current.Dispatcher.Invoke(() =>
    {
        exitRequested = true;
        System.Windows.Application.Current.Shutdown();
    });

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        if (exitRequested) return;
        e.Cancel = true;
        window.Hide();
        if (state.Settings.NotificationsEnabled)
        {
            icon.ShowBalloonTip(2000, "TwitchCategorySwitcher", "The app is still running in the system tray.", ToolTipIcon.Info);
        }
    }

    private void OnActivityAdded(object? sender, ActivityEntry entry)
    {
        if (!state.Settings.NotificationsEnabled || entry.Kind is not ("Twitch" or "Error")) return;
        icon.ShowBalloonTip(2500, "TwitchCategorySwitcher", entry.Message,
            entry.Kind == "Error" ? ToolTipIcon.Warning : ToolTipIcon.Info);
    }

    public void Dispose()
    {
        window.Closing -= OnWindowClosing;
        state.ActivityAdded -= OnActivityAdded;
        icon.DoubleClick -= OnDoubleClick;
        icon.Visible = false;
        icon.ContextMenuStrip?.Dispose();
        icon.Dispose();
        trayIcon.Dispose();
    }
}
