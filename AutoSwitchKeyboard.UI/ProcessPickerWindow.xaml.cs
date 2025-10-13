using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Windows;

namespace AutoSwitchKeyboard.UI;

public partial class ProcessPickerWindow : Window
{
    public record ProcItem(string Name, int Pid, string? Path, System.Windows.Media.ImageSource? Icon, string? Company);
    public ObservableCollection<ProcItem> Processes { get; } = new();
    public Process? SelectedProcess { get; private set; }

    public ProcessPickerWindow()
    {
        InitializeComponent();
        GridProcs.ItemsSource = Processes;
        LoadProcesses();
    }

    private void LoadProcesses()
    {
        Processes.Clear();
        foreach (var p in Process.GetProcesses().OrderBy(p => p.ProcessName))
        {
            string? path = null;
            try { path = p.MainModule?.FileName; } catch { }
            System.Windows.Media.ImageSource? icon = null;
            string? company = null;
            try
            {
                if (!string.IsNullOrEmpty(path) && System.IO.File.Exists(path))
                {
                    using var ico = System.Drawing.Icon.ExtractAssociatedIcon(path);
                    if (ico != null)
                        icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                            ico.Handle, System.Windows.Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                    var vi = System.Diagnostics.FileVersionInfo.GetVersionInfo(path);
                    company = vi.CompanyName;
                }
            }
            catch { }
            Processes.Add(new ProcItem(p.ProcessName, p.Id, path, icon, company));
        }
    }

    private void TxtFilter_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
    {
        var text = TxtFilter.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(text))
        {
            GridProcs.ItemsSource = Processes;
        }
        else
        {
            var list = Processes.Where(p =>
                    p.Name.Contains(text, StringComparison.OrdinalIgnoreCase) ||
                    ($"{p.Name}.exe").StartsWith(text, StringComparison.OrdinalIgnoreCase) ||
                    (!string.IsNullOrEmpty(p.Path) && p.Path.Contains(text, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(p.Company) && p.Company.Contains(text, StringComparison.OrdinalIgnoreCase))
                ).ToList();
            GridProcs.ItemsSource = list;
        }
    }

    private void GridProcs_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (GridProcs.SelectedItem is ProcItem item)
        {
            try { SelectedProcess = Process.GetProcessById(item.Pid); } catch { SelectedProcess = null; }
            DialogResult = true;
            Close();
        }
    }

    private void BtnRefresh_Click(object sender, RoutedEventArgs e)
    {
        LoadProcesses();
        TxtFilter_TextChanged(sender, null!);
    }

    private void BtnBrowse_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Microsoft.Win32.OpenFileDialog
        {
            Filter = "Executables (*.exe)|*.exe|All files (*.*)|*.*"
        };
        if (dlg.ShowDialog() == true)
        {
            try
            {
                var info = System.Diagnostics.FileVersionInfo.GetVersionInfo(dlg.FileName);
                var name = System.IO.Path.GetFileNameWithoutExtension(dlg.FileName);
                System.Windows.Media.ImageSource? icon = null;
                try
                {
                    using var ico = System.Drawing.Icon.ExtractAssociatedIcon(dlg.FileName);
                    if (ico != null)
                        icon = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                            ico.Handle, System.Windows.Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions());
                }
                catch { }
                var item = new ProcItem(name, 0, dlg.FileName, icon, info.CompanyName);
                GridProcs.ItemsSource = new[] { item };
                GridProcs.SelectedItem = item;
            }
            catch { }
        }
    }
}
