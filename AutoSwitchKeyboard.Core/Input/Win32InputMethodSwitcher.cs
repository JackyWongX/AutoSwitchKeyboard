using AutoSwitchKeyboard.Core.Abstractions;
using AutoSwitchKeyboard.Core.Interop;
using System;

namespace AutoSwitchKeyboard.Core.Input;

public class Win32InputMethodSwitcher : IInputMethodSwitcher
{
    public bool EnsureAndActivate(string klid)
    {
        if (string.IsNullOrWhiteSpace(klid) || klid.Length != 8)
            return false;

        var hkl = Win32.LoadKeyboardLayout(klid, Win32.KLF_ACTIVATE);
        if (hkl == IntPtr.Zero)
        {
            // 加载失败依旧尝试激活（有时系统已安装）
            hkl = (IntPtr)Convert.ToInt64(klid, 16);
        }

        var res = Win32.ActivateKeyboardLayout(hkl, Win32.KLF_SETFORPROCESS);
        return res != IntPtr.Zero;
    }
}
