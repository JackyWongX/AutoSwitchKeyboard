using System;
using System.Collections.Generic;

namespace AutoSwitchKeyboard.Core.Models;

public class AppConfig
{
    public string DefaultInputMethod { get; set; } = "00000409"; // 英文（美国）
    public int SwitchDelayMs { get; set; } = 250;
    public bool UseWinEventHook { get; set; } = true;
    public bool LaunchOnStartup { get; set; } = false;
    public string LogLevel { get; set; } = "Info";
    public List<MappingRule> Mappings { get; set; } = new();
    public List<string> Exclusions { get; set; } = new();
}

public class MappingRule
{
    public string ProcessName { get; set; } = string.Empty;
    public string? ProcessPath { get; set; }
    public string? WindowTitlePattern { get; set; }
    public string InputMethod { get; set; } = string.Empty; // KLID e.g. 00000409
    public string? ImeMode { get; set; } // ImeOn/ImeOff/Direct (best-effort)
    public bool Enabled { get; set; } = true;
    public int Priority { get; set; } = 0;
    public string? Notes { get; set; }
    public DateTime? LastModified { get; set; }
}
