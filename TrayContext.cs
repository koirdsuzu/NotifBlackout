using System.Drawing;
using System.Windows.Forms;

namespace NotifBlackout;

public sealed class TrayContext : ApplicationContext
{
    private readonly NotifyIcon _trayIcon;
    private readonly NotificationWatcher _watcher;
    private readonly AppSettings _settings;
    private SettingsPopup? _popup;

    public TrayContext()
    {
        _settings = AppSettings.Load();
        _watcher = new NotificationWatcher();

        _trayIcon = new NotifyIcon
        {
            Icon = SystemIcons.Shield, // 好きな .ico に差し替え可能
            Text = "NotifBlackout",
            Visible = true
        };
        // 左クリックでトグルパネルを開閉(=インジケーターから直接操作)
        _trayIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) TogglePopup();
        };

        var menu = new ContextMenuStrip();
        menu.Items.Add("設定を開く", null, (_, _) => TogglePopup());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("終了", null, (_, _) => ExitApp());
        _trayIcon.ContextMenuStrip = menu;

        // 起動時にレジストリを設定ファイルの状態へ同期
        StartupManager.SetStartup(_settings.StartupEnabled);
        ApplyEnabled(_settings.Enabled);
    }

    private void TogglePopup()
    {
        if (_popup is { IsDisposed: false })
        {
            _popup.Close();
            _popup = null;
            return;
        }

        _popup = new SettingsPopup(_settings.Enabled, _settings.StartupEnabled);
        _popup.EnabledToggled += OnEnabledToggled;
        _popup.StartupToggled += OnStartupToggled;
        _popup.FormClosed += (_, _) => _popup = null;

        var pos = Cursor.Position;
        var workArea = Screen.FromPoint(pos).WorkingArea;
        var x = System.Math.Min(pos.X, workArea.Right - _popup.Width);
        var y = workArea.Bottom - _popup.Height;
        _popup.Location = new Point(x, y);
        _popup.Show();
        _popup.Activate();
    }

    private void OnEnabledToggled(bool enabled)
    {
        _settings.Enabled = enabled;
        _settings.Save();
        ApplyEnabled(enabled);
    }

    private void OnStartupToggled(bool enabled)
    {
        _settings.StartupEnabled = enabled;
        _settings.Save();
        StartupManager.SetStartup(enabled);
    }

    private void ApplyEnabled(bool enabled)
    {
        if (enabled) _watcher.Start();
        else _watcher.Stop();
        _trayIcon.Text = enabled ? "NotifBlackout (有効)" : "NotifBlackout (無効)";
    }

    private void ExitApp()
    {
        _watcher.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        Application.Exit();
    }
}
