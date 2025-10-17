using AutoSwitchKeyboard.Core.Models;
using AutoSwitchKeyboard.Core.Services;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;

namespace AutoSwitchKeyboard.UI;

public partial class SettingsWindow : Window
{
    private readonly ConfigService _cfgService = new();
    private readonly KeyboardLayoutService _klService = new();
    private readonly StartupService _startupService = new();
    private AppConfig _config = new();
    public ObservableCollection<MappingRule> Rules { get; } = new();
    private readonly Models.InputMethodOption[] _imeOptions = new[]
    {
        new Models.InputMethodOption("中文", "00000804"),
        new Models.InputMethodOption("English", "00000409"),
    };

    public SettingsWindow()
    {
        InitializeComponent();
        LoadConfig();
        GridRules.ItemsSource = Rules;
        // 设置输入法下拉列表数据源
        var comboCol = ColInputMethod;
        if (comboCol != null)
        {
            comboCol.ItemsSource = _imeOptions;
        }
        // 填充默认输入法下拉
        try
        {
            var layouts = _klService.GetInstalledLayouts();
            CmbDefaultIme.ItemsSource = layouts;
        }
        catch { /* 容错，避免影响界面 */ }
    }

    private void LoadConfig()
    {
    _config = _cfgService.Load();
    // 绑定默认输入法下拉的选中值
    CmbDefaultIme.SelectedValue = _config.DefaultInputMethod;
        TxtDelay.Text = _config.SwitchDelayMs.ToString();
        ChkHook.IsChecked = _config.UseWinEventHook;
        // 开机启动状态：优先以注册表真实状态为准，如果配置不同步则矫正
        var isStartup = false;
        try { isStartup = _startupService.IsEnabled(); } catch { }
        _config.LaunchOnStartup = isStartup;
        ChkStartup.IsChecked = isStartup;
        Rules.Clear();
        foreach (var r in _config.Mappings)
            Rules.Add(r);
    }

    private void SaveConfig()
    {
        // 从下拉读取默认输入法 KLID；若未选中则保留原值
        if (CmbDefaultIme.SelectedValue is string klid && !string.IsNullOrWhiteSpace(klid))
            _config.DefaultInputMethod = klid;
        if (int.TryParse(TxtDelay.Text, out var d)) _config.SwitchDelayMs = d;
        _config.UseWinEventHook = ChkHook.IsChecked == true;
        _config.LaunchOnStartup = ChkStartup.IsChecked == true;
        _config.Mappings = new(System.Linq.Enumerable.ToList(Rules));
        _cfgService.Save(_config);
        // 同步开机启动到注册表
        try
        {
            if (_config.LaunchOnStartup) _startupService.Enable();
            else _startupService.Disable();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show($"设置开机启动失败：{ex.Message}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        // 通知监控器重载
        if (System.Windows.Application.Current is App app)
        {
            var hookField = typeof(App).GetField("_hookMonitor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            (hookField?.GetValue(app) as AutoSwitchKeyboard.Service.HookMonitor)?.ReloadConfig();
            var pollField = typeof(App).GetField("_pollMonitor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            (pollField?.GetValue(app) as AutoSwitchKeyboard.Service.ForegroundMonitor)?.ReloadConfig();
        }
    }

    private void ChkStartup_Click(object sender, RoutedEventArgs e)
    {
        // 立即应用并保存
        SaveConfig();
    }

    private void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        // 打开进程选择器
        var dlg = new ProcessPickerWindow();
        if (dlg.ShowDialog() == true && dlg.SelectedProcess != null)
        {
            var proc = dlg.SelectedProcess;
            var rule = new MappingRule
            {
                Enabled = true,
                ProcessName = proc.ProcessName + ".exe",
                ProcessPath = SafeGetPath(proc),
                InputMethod = _imeOptions[0].Klid, // 默认中文
                ImeMode = "ImeOn",
                Priority = 0,
                LastModified = DateTime.Now
            };
            Rules.Add(rule);
            SaveConfig();
        }
    }

    private void BtnEdit_Click(object sender, RoutedEventArgs e)
    {
        // 直接在表格编辑
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (GridRules.SelectedItem is MappingRule r) Rules.Remove(r);
        SaveConfig();
    }

    private void BtnReload_Click(object sender, RoutedEventArgs e)
    {
        LoadConfig();
    }

    private void BtnSave_Click(object sender, RoutedEventArgs e)
    {
    SaveConfig();
        System.Windows.MessageBox.Show("已保存配置", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private static string? SafeGetPath(Process p)
    {
        try { return p.MainModule?.FileName; } catch { return null; }
    }

    private void GridRules_CellEditEnding(object sender, System.Windows.Controls.DataGridCellEditEndingEventArgs e)
    {
        if (e.EditAction == System.Windows.Controls.DataGridEditAction.Commit)
        {
            if (e.Row.Item is MappingRule r)
            {
                r.LastModified = DateTime.Now;
                // 根据选择的 KLID 更新 imeMode（简单映射：中文->ImeOn；English->Direct）
                if (string.Equals(r.InputMethod, "00000804", StringComparison.OrdinalIgnoreCase))
                    r.ImeMode = "ImeOn";
                else if (string.Equals(r.InputMethod, "00000409", StringComparison.OrdinalIgnoreCase))
                    r.ImeMode = "Direct";
            }
            SaveConfig();
        }
    }
}
