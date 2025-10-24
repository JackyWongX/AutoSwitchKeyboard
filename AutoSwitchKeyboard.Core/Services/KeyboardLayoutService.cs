using AutoSwitchKeyboard.Core.Models;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Runtime.Versioning;

namespace AutoSwitchKeyboard.Core.Services;

[SupportedOSPlatform("windows")]
public class KeyboardLayoutService
{
    // 读取注册表 Keyboard Layouts 获取 KLID -> 名称
    public IReadOnlyList<KeyboardLayoutInfo> GetInstalledLayouts()
    {
        var list = new List<KeyboardLayoutInfo>();
        using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Keyboard Layouts");
        if (key == null) return list;
        foreach (var sub in key.GetSubKeyNames())
        {
            using var subKey = key.OpenSubKey(sub);
            if (subKey == null) continue;
            var text = subKey.GetValue("Layout Display Name") as string;
            var name = subKey.GetValue("Layout Text") as string;
            // Layout Display Name 为资源引用（如 @%SystemRoot%\system32\input.dll,-5000），这里优先用 Layout Text 作为友好名
            var display = !string.IsNullOrWhiteSpace(name) ? name : (text ?? sub);
            list.Add(new KeyboardLayoutInfo { Klid = sub, DisplayName = display });
        }
        // 去重并按名称排序
        return list
            .GroupBy(i => i.Klid, StringComparer.OrdinalIgnoreCase)
            .Select(g => g.First())
            .OrderBy(i => i.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }
}
