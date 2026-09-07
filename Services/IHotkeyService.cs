using System;

namespace GhostOverlay.Windows.Services
{
    public enum HotkeyAction
    {
        ShowWindow,
        OcrCapture,
        ProcessSolution,
        ResetState,
        ToggleWindow,
        MoveLeft,
        MoveRight,
        MoveUp,
        MoveDown
    }

    public interface IHotkeyService
    {
        event Action<HotkeyAction>? HotkeyTriggered;
        void RegisterGlobalHotkeys(IntPtr hwnd);
        void UnregisterGlobalHotkeys(IntPtr hwnd);
        void HandleHotKeyMessage(int hotkeyId);
    }
}
