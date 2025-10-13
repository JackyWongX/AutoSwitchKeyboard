using AutoSwitchKeyboard.Core.Abstractions;
using AutoSwitchKeyboard.Core.Input;
using AutoSwitchKeyboard.Core.Logging;
using AutoSwitchKeyboard.Core.Services;
using AutoSwitchKeyboard.Service;
using AutoSwitchKeyboard.Core.Interop;
using System.Windows;
using Forms = System.Windows.Forms;

namespace AutoSwitchKeyboard.UI;

public partial class App : System.Windows.Application
{
    private Forms.NotifyIcon? _tray;
    private ForegroundMonitor? _monitor;
    private ILogger? _logger;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // 初始化服务
        _logger = new FileLogger();
        var cfg = new ConfigService();
        var switcher = new Win32InputMethodSwitcher();
        _monitor = new ForegroundMonitor(_logger, cfg, switcher);
        _monitor.Start();

        // 托盘
        _tray = new Forms.NotifyIcon
        {
            Text = "AutoSwitchKeyboard",
            Icon = System.Drawing.SystemIcons.Information,
            Visible = true
        };
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("打开设置", null, (_, __) => ShowSettings());
        menu.Items.Add("暂停/恢复", null, (_, __) => _monitor!.TogglePause());
        menu.Items.Add("切到默认输入法", null, (_, __) =>
        {
            var cfgSvc = new ConfigService();
            var c = cfgSvc.Load();
            var hwnd = Win32.GetForegroundWindow();
            new Win32InputMethodSwitcher().EnsureAndActivate(c.DefaultInputMethod, hwnd);
        });
        menu.Items.Add("重新加载配置", null, (_, __) => _monitor!.ReloadConfig());
        menu.Items.Add("退出", null, (_, __) => ExitApp());
        _tray.ContextMenuStrip = menu;

        // 不显示任何窗口，常驻托盘
    }

    private void ShowSettings()
    {
        var w = new SettingsWindow();
        w.Show();
        w.Activate();
    }

    private void ExitApp()
    {
        _monitor?.Dispose();
        if (_tray != null)
        {
            _tray.Visible = false;
            _tray.Dispose();
        }
        Shutdown();
    }
}

