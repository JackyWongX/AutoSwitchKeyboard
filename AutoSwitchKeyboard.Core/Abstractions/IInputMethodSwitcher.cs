namespace AutoSwitchKeyboard.Core.Abstractions;

public interface IInputMethodSwitcher
{
    bool EnsureAndActivate(string klid, System.IntPtr targetHwnd);
}
