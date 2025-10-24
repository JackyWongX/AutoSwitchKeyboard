using Microsoft.Win32;
using System;
using System.IO;
using System.Runtime.Versioning;

namespace AutoSwitchKeyboard.Core.Services;

[SupportedOSPlatform("windows")]
public class StartupService
{
    private const string RunKeyPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";
    private readonly string _appName;
    private readonly string _exePath;

    public StartupService(string? appName = null, string? exePath = null)
    {
        _appName = appName ?? "AutoSwitchKeyboard";
        _exePath = exePath ?? GetDefaultExePath();
    }

    private static string GetDefaultExePath()
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (!string.IsNullOrEmpty(exe)) return exe;
        }
        catch { }
        return Path.Combine(AppContext.BaseDirectory, "AutoSwitchKeyboard.UI.exe");
    }

    public bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
        if (key == null) return false;
        var val = key.GetValue(_appName) as string;
        return !string.IsNullOrEmpty(val);
    }

    public void Enable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true) ??
                        Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);
        if (key == null) throw new InvalidOperationException("无法打开或创建注册表 Run 项");

        // 使用带双引号的完整路径，避免空格问题
        var cmd = $"\"{_exePath}\"";
        key.SetValue(_appName, cmd, RegistryValueKind.String);
    }

    public void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
        if (key == null) return;
        key.DeleteValue(_appName, false);
    }
}
