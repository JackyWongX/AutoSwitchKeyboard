using AutoSwitchKeyboard.Core.Models;
using AutoSwitchKeyboard.Core.Services;
using System.Collections.ObjectModel;
using System.Windows;

namespace AutoSwitchKeyboard.UI;

public partial class SettingsWindow : Window
{
    private readonly ConfigService _cfgService = new();
    private AppConfig _config = new();
    public ObservableCollection<MappingRule> Rules { get; } = new();

    public SettingsWindow()
    {
        InitializeComponent();
        LoadConfig();
        GridRules.ItemsSource = Rules;
    }

    private void LoadConfig()
    {
        _config = _cfgService.Load();
        TxtDefaultKLID.Text = _config.DefaultInputMethod;
        TxtDelay.Text = _config.SwitchDelayMs.ToString();
        ChkHook.IsChecked = _config.UseWinEventHook;
        Rules.Clear();
        foreach (var r in _config.Mappings)
            Rules.Add(r);
    }

    private void SaveConfig()
    {
        _config.DefaultInputMethod = TxtDefaultKLID.Text.Trim();
        if (int.TryParse(TxtDelay.Text, out var d)) _config.SwitchDelayMs = d;
        _config.UseWinEventHook = ChkHook.IsChecked == true;
        _config.Mappings = new(System.Linq.Enumerable.ToList(Rules));
        _cfgService.Save(_config);
    }

    private void BtnAdd_Click(object sender, RoutedEventArgs e)
    {
        Rules.Add(new MappingRule { Enabled = true, ProcessName = "notepad.exe", InputMethod = "00000409", Priority = 0 });
    }

    private void BtnEdit_Click(object sender, RoutedEventArgs e)
    {
        // 简易版本：直接在表格内编辑，无单独对话框
    }

    private void BtnDelete_Click(object sender, RoutedEventArgs e)
    {
        if (GridRules.SelectedItem is MappingRule r) Rules.Remove(r);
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
}
