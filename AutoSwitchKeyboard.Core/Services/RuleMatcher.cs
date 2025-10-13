using AutoSwitchKeyboard.Core.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace AutoSwitchKeyboard.Core.Services;

public static class RuleMatcher
{
    public static MappingRule? Match(AppConfig config, string processName, string? processPath, string? windowTitle)
    {
        var pn = processName;
        var pnNoExt = pn.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? pn[..^4] : pn;
        if (config.Exclusions.Any(e => string.Equals(e, pn, StringComparison.OrdinalIgnoreCase) || string.Equals(e, pnNoExt, StringComparison.OrdinalIgnoreCase)))
            return null;

        var rules = config.Mappings
            .Where(r => r.Enabled)
            .OrderByDescending(r => r.Priority)
            .ToList();

        foreach (var r in rules)
        {
            if (!string.IsNullOrWhiteSpace(r.ProcessPath))
            {
                if (!string.Equals(processPath ?? string.Empty, r.ProcessPath, StringComparison.OrdinalIgnoreCase))
                    continue;
            }
            if (!string.Equals(r.ProcessName, pn, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(r.ProcessName, pnNoExt, StringComparison.OrdinalIgnoreCase))
            {
                var rNoExt = r.ProcessName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? r.ProcessName[..^4] : r.ProcessName;
                if (!string.Equals(rNoExt, pnNoExt, StringComparison.OrdinalIgnoreCase))
                    continue;
            }
            if (!string.IsNullOrWhiteSpace(r.WindowTitlePattern))
            {
                try
                {
                    if (windowTitle is null) continue;
                    if (!Regex.IsMatch(windowTitle, r.WindowTitlePattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                        continue;
                }
                catch
                {
                    // 正则异常则视为不匹配
                    continue;
                }
            }
            return r;
        }
        return null;
    }
}
