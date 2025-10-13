using AutoSwitchKeyboard.Core.Abstractions;
using AutoSwitchKeyboard.Core.Interop;
using AutoSwitchKeyboard.Core.Models;
using AutoSwitchKeyboard.Core.Services;
using System;
using System.Diagnostics;
using System.Text;

namespace AutoSwitchKeyboard.Service;

public class HookMonitor : IDisposable
{
    private readonly ILogger _logger;
    private readonly ConfigService _configService;
    private readonly IInputMethodSwitcher _switcher;
    private AppConfig _config;
    private IntPtr _hook = IntPtr.Zero;
    private readonly Win32.WinEventDelegate _callback;
    private IntPtr _lastHwnd = IntPtr.Zero;
    public bool Paused { get; private set; }

    public HookMonitor(ILogger logger, ConfigService configService, IInputMethodSwitcher switcher)
    {
        _logger = logger;
        _configService = configService;
        _switcher = switcher;
        _config = _configService.Load();
        _callback = OnWinEvent;
    }

    public void Start()
    {
        _hook = Win32.SetWinEventHook(Win32.EVENT_SYSTEM_FOREGROUND, Win32.EVENT_SYSTEM_FOREGROUND, IntPtr.Zero, _callback, 0, 0,
            Win32.WINEVENT_OUTOFCONTEXT | Win32.WINEVENT_SKIPOWNPROCESS);
    }

    public void Stop()
    {
        if (_hook != IntPtr.Zero)
        {
            Win32.UnhookWinEvent(_hook);
            _hook = IntPtr.Zero;
        }
    }

    public void TogglePause() => Paused = !Paused;
    public void ReloadConfig() => _config = _configService.Load();

    private void OnWinEvent(IntPtr hWinEventHook, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
    {
        if (Paused) return;
        if (hwnd == IntPtr.Zero) return;
        if (hwnd == _lastHwnd) return;
        _lastHwnd = hwnd;
        try
        {
            System.Threading.Thread.Sleep(_config.SwitchDelayMs);
            var info = GetForegroundInfo(hwnd);
            if (info is null) return;
            var rule = RuleMatcher.Match(_config, info.Value.ProcessName, info.Value.ProcessPath, info.Value.WindowTitle);
            var target = rule?.InputMethod ?? _config.DefaultInputMethod;
            var ok = _switcher.EnsureAndActivate(target, info.Value.Hwnd);
            var mode = rule?.ImeMode ?? GuessImeModeForKlid(target);
            if (mode != null)
                TrySetImeMode(info.Value.Hwnd, mode);
            _logger.Info($"[Hook] Switch to {target} for {info.Value.ProcessName} ({info.Value.WindowTitle}), ok={ok}, imeMode={mode}");
        }
        catch (Exception ex)
        {
            _logger.Error(ex.ToString());
        }
    }

    private static ForegroundWindowInfo? GetForegroundInfo(IntPtr hwnd)
    {
        uint pid;
        Win32.GetWindowThreadProcessId(hwnd, out pid);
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
            try { path = p.MainModule?.FileName; } catch { }
            return new ForegroundWindowInfo(hwnd, (uint)p.Id, p.ProcessName + ".exe", path, title);
        }
        catch
        {
            return null;
        }
    }

    private static string? GuessImeModeForKlid(string klid)
    {
        if (string.IsNullOrWhiteSpace(klid)) return null;
        var k = klid.ToLowerInvariant();
        if (k == "00000804" || k == "00000404") return "ImeOn";
        if (k == "00000409") return "Direct";
        return null;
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
                        conv |= Win32.IME_CMODE_NATIVE;
                        Win32.ImmSetConversionStatus(hImc, conv, sent);
                    }
                }
                else
                {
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
        catch { }
    }

    public void Dispose() => Stop();
}
