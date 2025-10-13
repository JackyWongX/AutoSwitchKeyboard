using AutoSwitchKeyboard.Core.Abstractions;
using AutoSwitchKeyboard.Core.Interop;
using AutoSwitchKeyboard.Core.Models;
using AutoSwitchKeyboard.Core.Services;
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Timers;

namespace AutoSwitchKeyboard.Service;

public class ForegroundMonitor : IDisposable
{
    private readonly ILogger _logger;
    private readonly ConfigService _configService;
    private readonly IInputMethodSwitcher _switcher;
    private AppConfig _config;
    private readonly System.Timers.Timer _timer;
    private IntPtr _lastHwnd = IntPtr.Zero;

    public bool Paused { get; private set; }

    public ForegroundMonitor(ILogger logger, ConfigService configService, IInputMethodSwitcher switcher)
    {
        _logger = logger;
        _configService = configService;
        _switcher = switcher;
        _config = _configService.Load();
        _timer = new System.Timers.Timer(300) { AutoReset = true };
        _timer.Elapsed += OnTick;
    }

    public void Start() => _timer.Start();
    public void Stop() => _timer.Stop();
    public void TogglePause() => Paused = !Paused;
    public void ReloadConfig() => _config = _configService.Load();

    private void OnTick(object? sender, ElapsedEventArgs e)
    {
        try
        {
            if (Paused) return;
            var hwnd = Win32.GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return;
            if (hwnd == _lastHwnd) return;
            _lastHwnd = hwnd;

            // 延迟，保证窗口稳定
            Thread.Sleep(_config.SwitchDelayMs);

            var info = GetForegroundInfo(hwnd);
            if (info is null) return;

            var rule = RuleMatcher.Match(_config, info.Value.ProcessName, info.Value.ProcessPath, info.Value.WindowTitle);
            var target = rule?.InputMethod ?? _config.DefaultInputMethod;
            var ok = _switcher.EnsureAndActivate(target, info.Value.Hwnd);
            // 依据 imeMode 或 KLID 推断尝试设置 IME 开关（如中文模式）
            var mode = rule?.ImeMode ?? GuessImeModeForKlid(target);
            if (mode != null)
            {
                TrySetImeMode(info.Value.Hwnd, mode);
            }
            _logger.Info($"Switch to {target} for {info.Value.ProcessName} ({info.Value.WindowTitle}), ok={ok}, imeMode={mode}");
        }
        catch (Exception ex)
        {
            _logger.Error(ex.ToString());
        }
    }

    private static string? GuessImeModeForKlid(string klid)
    {
        if (string.IsNullOrWhiteSpace(klid)) return null;
        var k = klid.ToLowerInvariant();
        // 简体中文 00000804、繁体中文 00000404 等：按中文模式
        if (k == "00000804" || k == "00000404") return "ImeOn";
        // 英文（美国）00000409：按直接输入
        if (k == "00000409") return "Direct";
        return null;
    }

    private static ForegroundWindowInfo? GetForegroundInfo(IntPtr hwnd)
    {
        uint pid;
        var tid = Win32.GetWindowThreadProcessId(hwnd, out pid);
        if (pid == 0) return null;
        try
        {
            using var p = Process.GetProcessById((int)pid);
            string? title = null;
            var len = Win32.GetWindowTextLength(hwnd);
            if (len > 0)
            {
                var sb = new StringBuilder(len + 1);
                Win32.GetWindowText(hwnd, sb, sb.Capacity);
                title = sb.ToString();
            }
            string? path = null;
            try { path = p.MainModule?.FileName; } catch { /* 有时会因权限失败 */ }
            return new ForegroundWindowInfo(hwnd, (uint)p.Id, p.ProcessName + ".exe", path, title);
        }
        catch
        {
            return null;
        }
    }

    private static void TrySetImeMode(IntPtr hwnd, string imeMode)
    {
        try
        {
            if (hwnd == IntPtr.Zero) return;
            var hImc = Win32.ImmGetContext(hwnd);
            if (hImc == IntPtr.Zero) return;
            try
            {
                if (imeMode.Equals("ImeOn", StringComparison.OrdinalIgnoreCase))
                {
                    Win32.ImmSetOpenStatus(hImc, true);
                    if (Win32.ImmGetConversionStatus(hImc, out var conv, out var sent))
                    {
                        conv |= Win32.IME_CMODE_NATIVE; // 本地语言（中文）
                        Win32.ImmSetConversionStatus(hImc, conv, sent);
                    }
                }
                else if (imeMode.Equals("ImeOff", StringComparison.OrdinalIgnoreCase) || imeMode.Equals("Direct", StringComparison.OrdinalIgnoreCase))
                {
                    // 关闭 IME 或设置为直接输入
                    Win32.ImmSetOpenStatus(hImc, false);
                    if (Win32.ImmGetConversionStatus(hImc, out var conv, out var sent))
                    {
                        conv &= ~Win32.IME_CMODE_NATIVE;
                        Win32.ImmSetConversionStatus(hImc, conv, sent);
                    }
                }
            }
            finally
            {
                Win32.ImmReleaseContext(hwnd, hImc);
            }
        }
        catch
        {
            // 忽略设置失败，某些现代 IME 可能不完全支持 IMM32
        }
    }

    public void Dispose()
    {
        _timer.Dispose();
    }
}
