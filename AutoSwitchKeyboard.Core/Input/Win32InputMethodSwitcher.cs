using AutoSwitchKeyboard.Core.Abstractions;
using AutoSwitchKeyboard.Core.Interop;
using System;

namespace AutoSwitchKeyboard.Core.Input;

public class Win32InputMethodSwitcher : IInputMethodSwitcher
{
    public bool EnsureAndActivate(string klid, IntPtr targetHwnd)
    {
        if (string.IsNullOrWhiteSpace(klid) || klid.Length != 8)
            return false;

        var hkl = Win32.LoadKeyboardLayout(klid, Win32.KLF_ACTIVATE);
        if (hkl == IntPtr.Zero)
        {
            // 加载失败依旧尝试激活（有时系统已安装）
            hkl = (IntPtr)Convert.ToInt64(klid, 16);
        }

        // 优先向目标窗口发 WM_INPUTLANGCHANGEREQUEST
        if (targetHwnd != IntPtr.Zero)
        {
            var sm = Win32.SendMessage(targetHwnd, (uint)Win32.WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, hkl);
            if (sm != IntPtr.Zero)
                return true;
            var ok = Win32.PostMessage(targetHwnd, (uint)Win32.WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, hkl);
            if (ok) return true;
        }

        // 后备：对本进程激活
        var res = Win32.ActivateKeyboardLayout(hkl, Win32.KLF_SETFORPROCESS);
        return res != IntPtr.Zero;
    }
}
