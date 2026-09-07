using System;
using System.Collections.Generic;
using System.Diagnostics;
using GhostOverlay.Windows.Interop;

namespace GhostOverlay.Windows.Services
{
    public class HotkeyService : IHotkeyService
    {
        public event Action<HotkeyAction>? HotkeyTriggered;
        private readonly Dictionary<int, HotkeyAction> _registeredHotkeys = new();
        private IntPtr _hwnd = IntPtr.Zero;

        private const int ID_SHOW_WINDOW = 9001;
        private const int ID_OCR_CAPTURE = 9002;
        private const int ID_PROCESS = 9003;
        private const int ID_RESET = 9004;
        private const int ID_TOGGLE_WINDOW = 9005;
        private const int ID_MOVE_LEFT = 9006;
        private const int ID_MOVE_RIGHT = 9007;
        private const int ID_MOVE_UP = 9008;
        private const int ID_MOVE_DOWN = 9009;

        public void RegisterGlobalHotkeys(IntPtr hwnd)
        {
            _hwnd = hwnd;
            if (_hwnd == IntPtr.Zero) return;

            UnregisterGlobalHotkeys(hwnd);

            // Show / Center: Ctrl + Shift + Space
            Register(ID_SHOW_WINDOW, NativeMethods.MOD_CONTROL | NativeMethods.MOD_SHIFT | NativeMethods.MOD_NOREPEAT, NativeMethods.VK_SPACE, HotkeyAction.ShowWindow);

            // OCR Screen Capture: Ctrl + Shift + H
            Register(ID_OCR_CAPTURE, NativeMethods.MOD_CONTROL | NativeMethods.MOD_SHIFT | NativeMethods.MOD_NOREPEAT, NativeMethods.VK_H, HotkeyAction.OcrCapture);

            // Solve / Process: Ctrl + Enter
            Register(ID_PROCESS, NativeMethods.MOD_CONTROL | NativeMethods.MOD_NOREPEAT, NativeMethods.VK_RETURN, HotkeyAction.ProcessSolution);

            // Reset: Ctrl + Shift + R
            Register(ID_RESET, NativeMethods.MOD_CONTROL | NativeMethods.MOD_SHIFT | NativeMethods.MOD_NOREPEAT, NativeMethods.VK_R, HotkeyAction.ResetState);

            // Toggle Window: Ctrl + Shift + B
            Register(ID_TOGGLE_WINDOW, NativeMethods.MOD_CONTROL | NativeMethods.MOD_SHIFT | NativeMethods.MOD_NOREPEAT, NativeMethods.VK_B, HotkeyAction.ToggleWindow);

            // Movement: Ctrl + Alt + Arrow Keys
            Register(ID_MOVE_LEFT, NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, NativeMethods.VK_LEFT, HotkeyAction.MoveLeft);
            Register(ID_MOVE_RIGHT, NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, NativeMethods.VK_RIGHT, HotkeyAction.MoveRight);
            Register(ID_MOVE_UP, NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, NativeMethods.VK_UP, HotkeyAction.MoveUp);
            Register(ID_MOVE_DOWN, NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT, NativeMethods.VK_DOWN, HotkeyAction.MoveDown);
        }

        private void Register(int id, uint modifiers, uint vk, HotkeyAction action)
        {
            bool success = NativeMethods.RegisterHotKey(_hwnd, id, modifiers, vk);
            if (success)
            {
                _registeredHotkeys[id] = action;
                Debug.WriteLine($"[GhostOverlay] Registered hotkey id={id} for {action}");
            }
            else
            {
                Debug.WriteLine($"[GhostOverlay] Failed to register hotkey id={id} for {action}");
            }
        }

        public void UnregisterGlobalHotkeys(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero) return;

            foreach (var kvp in _registeredHotkeys)
            {
                NativeMethods.UnregisterHotKey(hwnd, kvp.Key);
            }
            _registeredHotkeys.Clear();
        }

        public void HandleHotKeyMessage(int hotkeyId)
        {
            if (_registeredHotkeys.TryGetValue(hotkeyId, out var action))
            {
                HotkeyTriggered?.Invoke(action);
            }
        }
    }
}
