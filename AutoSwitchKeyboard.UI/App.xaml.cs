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
    private ForegroundMonitor? _pollMonitor;
    private HookMonitor? _hookMonitor;
    private ILogger? _logger;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        // 初始化服务
        _logger = new FileLogger();
        var cfg = new ConfigService();
        // 自愈开机启动状态
        try
        {
            var c = cfg.Load();
            var startup = new StartupService();
            var real = startup.IsEnabled();
            if (c.LaunchOnStartup && !real) startup.Enable();
            else if (!c.LaunchOnStartup && real) startup.Disable();
        }
        catch { }
        var switcher = new Win32InputMethodSwitcher();
        if (cfg.Load().UseWinEventHook)
        {
            _hookMonitor = new HookMonitor(_logger, cfg, switcher);
            _hookMonitor.Start();
        }
        else
        {
            _pollMonitor = new ForegroundMonitor(_logger, cfg, switcher);
            _pollMonitor.Start();
        }

        // 托盘
        _tray = new Forms.NotifyIcon
        {
            Text = "AutoSwitchKeyboard",
            Icon = System.Drawing.SystemIcons.Information,
            Visible = true
        };
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("打开设置", null, (_, __) => ShowSettings());
    menu.Items.Add("暂停/恢复", null, (_, __) => { _hookMonitor?.TogglePause(); _pollMonitor?.TogglePause(); });
        menu.Items.Add("切到默认输入法", null, (_, __) =>
        {
            var cfgSvc = new ConfigService();
            var c = cfgSvc.Load();
            var hwnd = Win32.GetForegroundWindow();
            new Win32InputMethodSwitcher().EnsureAndActivate(c.DefaultInputMethod, hwnd);
        });
    menu.Items.Add("重新加载配置", null, (_, __) => { _hookMonitor?.ReloadConfig(); _pollMonitor?.ReloadConfig(); });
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
    _hookMonitor?.Dispose();
    _pollMonitor?.Dispose();
        if (_tray != null)
        {
            _tray.Visible = false;
            _tray.Dispose();
        }
        Shutdown();
    }
}

