using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;

namespace GhostOverlay
{
    public partial class MainWindow : Window
    {
        private const int HOTKEY_ID_TOGGLE        = 9001;
        private const int HOTKEY_ID_CENTER        = 9002;
        private const int HOTKEY_ID_RESET         = 9003;
        private const int HOTKEY_ID_OCR           = 9004;
        private const int HOTKEY_ID_SOLVE         = 9005;
        private const int HOTKEY_ID_MOVE_LEFT     = 9006;
        private const int HOTKEY_ID_MOVE_RIGHT    = 9007;
        private const int HOTKEY_ID_MOVE_UP       = 9008;
        private const int HOTKEY_ID_MOVE_DOWN     = 9009;
        private const int HOTKEY_ID_CLICK_THROUGH = 9010;

        // Modifiers
        private const uint MOD_ALT      = 0x0001;
        private const uint MOD_CONTROL  = 0x0002;
        private const uint MOD_SHIFT    = 0x0004;
        private const uint MOD_NOREPEAT = 0x4000;

        // Windows Messages & Virtual Keys
        private const int WM_HOTKEY = 0x0312;
        private const uint VK_SPACE  = 0x20;
        private const uint VK_RETURN = 0x0D;
        private const uint VK_LEFT   = 0x25;
        private const uint VK_UP     = 0x26;
        private const uint VK_RIGHT  = 0x27;
        private const uint VK_DOWN   = 0x28;
        private const uint VK_B      = 0x42;
        private const uint VK_H      = 0x48;
        private const uint VK_R      = 0x52;
        private const uint VK_T      = 0x54;

        // Window Styles & Affinity
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW  = 0x00000080;
        private const int WS_EX_LAYERED     = 0x00080000;

        // Stealth / Capture Exclusion
        private const uint WDA_NONE               = 0x00000000;
        private const uint WDA_MONITOR            = 0x00000001;
        private const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011; // Windows 10 2004+ / Windows 11 stealth

        private const int MoveStep = 50;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern uint SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr", SetLastError = true)]
        private static extern IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr", SetLastError = true)]
        private static extern IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        private IntPtr _hwnd = IntPtr.Zero;
        private HwndSource? _hwndSource;
        private bool _isClickThrough = false;
        private bool _isStealthEnabled = true;

        public MainWindow()
        {
            InitializeComponent();
            DataContext = new OverlayViewModel();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            _hwnd = new WindowInteropHelper(this).Handle;
            _hwndSource = HwndSource.FromHwnd(_hwnd);
            _hwndSource?.AddHook(HwndHook);

            // Enable Stealth Mode: Window is excluded from Zoom, Teams, Meet, Discord, OBS, and Snipping Tool
            SetStealthMode(_isStealthEnabled);

            // Hide from Alt+Tab
            ApplyToolWindowStyle();

            // Ensure window positioning mode is manual for programmatic nudges
            double screenWidth = SystemParameters.WorkArea.Width;
            double screenHeight = SystemParameters.WorkArea.Height;
            Left = Math.Max(0, (screenWidth - Width) / 2);
            Top = Math.Max(0, (screenHeight - Height) / 3);
            WindowStartupLocation = WindowStartupLocation.Manual;

            // Register Global Hotkeys:
            // 1. Ctrl + Shift + B (Toggle Show/Hide)
            TryRegisterHotKey(HOTKEY_ID_TOGGLE, MOD_CONTROL | MOD_SHIFT, VK_B, "Ctrl+Shift+B (Toggle)");

            // 2. Ctrl + Shift + Space (Center & Show)
            TryRegisterHotKey(HOTKEY_ID_CENTER, MOD_CONTROL | MOD_SHIFT, VK_SPACE, "Ctrl+Shift+Space (Center)");

            // 3. Ctrl + Shift + H (Screen Capture & OCR)
            TryRegisterHotKey(HOTKEY_ID_OCR, MOD_CONTROL | MOD_SHIFT, VK_H, "Ctrl+Shift+H (OCR)");

            // 4. Ctrl + Shift + Enter (Solve Current Screen)
            TryRegisterHotKey(HOTKEY_ID_SOLVE, MOD_CONTROL | MOD_SHIFT, VK_RETURN, "Ctrl+Shift+Enter (Solve)");

            // 5. Ctrl + Shift + R (Reset State & Cancel Tasks)
            TryRegisterHotKey(HOTKEY_ID_RESET, MOD_CONTROL | MOD_SHIFT, VK_R, "Ctrl+Shift+R (Reset)");

            // 6. Ctrl + Shift + T (Toggle Click-Through Mode)
            TryRegisterHotKey(HOTKEY_ID_CLICK_THROUGH, MOD_CONTROL | MOD_SHIFT, VK_T, "Ctrl+Shift+T (ClickThrough)");

            // 7. Ctrl + Alt + Arrow Keys (Move Window)
            TryRegisterHotKey(HOTKEY_ID_MOVE_LEFT, MOD_CONTROL | MOD_ALT, VK_LEFT, "Ctrl+Alt+Left");
            TryRegisterHotKey(HOTKEY_ID_MOVE_RIGHT, MOD_CONTROL | MOD_ALT, VK_RIGHT, "Ctrl+Alt+Right");
            TryRegisterHotKey(HOTKEY_ID_MOVE_UP, MOD_CONTROL | MOD_ALT, VK_UP, "Ctrl+Alt+Up");
            TryRegisterHotKey(HOTKEY_ID_MOVE_DOWN, MOD_CONTROL | MOD_ALT, VK_DOWN, "Ctrl+Alt+Down");

            InputBox.Focus();
        }

        public void SetStealthMode(bool enable)
        {
            if (_hwnd == IntPtr.Zero) return;

            _isStealthEnabled = enable;
            uint affinity = enable ? WDA_EXCLUDEFROMCAPTURE : WDA_NONE;
            uint result = SetWindowDisplayAffinity(_hwnd, affinity);

            // Fallback for older Windows 10 versions where 0x11 is not supported
            if (result == 0 && enable)
            {
                result = SetWindowDisplayAffinity(_hwnd, WDA_MONITOR);
            }

            Debug.WriteLine($"[GhostOverlay] SetWindowDisplayAffinity: {affinity} (Success={result != 0})");
        }

        public void SetClickThrough(bool enable)
        {
            if (_hwnd == IntPtr.Zero) return;

            _isClickThrough = enable;
            IntPtr style = GetWindowLongPtr(_hwnd, GWL_EXSTYLE);
            long currentStyle = style.ToInt64();

            if (enable)
            {
                currentStyle |= (WS_EX_TRANSPARENT | WS_EX_LAYERED);
            }
            else
            {
                currentStyle &= ~WS_EX_TRANSPARENT;
            }

            SetWindowLongPtr(_hwnd, GWL_EXSTYLE, new IntPtr(currentStyle));
            Debug.WriteLine($"[GhostOverlay] SetClickThrough: {enable}");
        }

        public void ToggleClickThrough()
        {
            SetClickThrough(!_isClickThrough);
        }

        private void ApplyToolWindowStyle()
        {
            if (_hwnd == IntPtr.Zero) return;

            IntPtr style = GetWindowLongPtr(_hwnd, GWL_EXSTYLE);
            long currentStyle = style.ToInt64();
            currentStyle |= WS_EX_TOOLWINDOW;
            SetWindowLongPtr(_hwnd, GWL_EXSTYLE, new IntPtr(currentStyle));
        }

        private void TryRegisterHotKey(int id, uint modifiers, uint vk, string name)
        {
            // First attempt with MOD_NOREPEAT
            bool success = RegisterHotKey(_hwnd, id, modifiers | MOD_NOREPEAT, vk);
            if (!success)
            {
                // Fallback without MOD_NOREPEAT
                success = RegisterHotKey(_hwnd, id, modifiers, vk);
            }

            if (success)
            {
                Debug.WriteLine($"[GhostOverlay] Registered Hotkey: {name}");
            }
            else
            {
                int error = Marshal.GetLastWin32Error();
                Debug.WriteLine($"[GhostOverlay] Failed to register Hotkey {name}. Win32 Error: {error}");
            }
        }

        private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (_hwnd != IntPtr.Zero)
            {
                UnregisterHotKey(_hwnd, HOTKEY_ID_TOGGLE);
                UnregisterHotKey(_hwnd, HOTKEY_ID_CENTER);
                UnregisterHotKey(_hwnd, HOTKEY_ID_OCR);
                UnregisterHotKey(_hwnd, HOTKEY_ID_SOLVE);
                UnregisterHotKey(_hwnd, HOTKEY_ID_RESET);
                UnregisterHotKey(_hwnd, HOTKEY_ID_CLICK_THROUGH);
                UnregisterHotKey(_hwnd, HOTKEY_ID_MOVE_LEFT);
                UnregisterHotKey(_hwnd, HOTKEY_ID_MOVE_RIGHT);
                UnregisterHotKey(_hwnd, HOTKEY_ID_MOVE_UP);
                UnregisterHotKey(_hwnd, HOTKEY_ID_MOVE_DOWN);
            }
            _hwndSource?.RemoveHook(HwndHook);
        }

        private IntPtr HwndHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY)
            {
                int id = wParam.ToInt32();
                switch (id)
                {
                    case HOTKEY_ID_TOGGLE:
                        ToggleOverlay();
                        handled = true;
                        break;
                    case HOTKEY_ID_CENTER:
                        CenterAndShowOverlay();
                        handled = true;
                        break;
                    case HOTKEY_ID_OCR:
                        ExecuteCaptureAndOcr();
                        handled = true;
                        break;
                    case HOTKEY_ID_SOLVE:
                        ExecuteSolveScreen();
                        handled = true;
                        break;
                    case HOTKEY_ID_RESET:
                        PerformReset();
                        handled = true;
                        break;
                    case HOTKEY_ID_CLICK_THROUGH:
                        ToggleClickThrough();
                        handled = true;
                        break;
                    case HOTKEY_ID_MOVE_LEFT:
                        MoveWindowRelative(-1, 0);
                        handled = true;
                        break;
                    case HOTKEY_ID_MOVE_RIGHT:
                        MoveWindowRelative(1, 0);
                        handled = true;
                        break;
                    case HOTKEY_ID_MOVE_UP:
                        MoveWindowRelative(0, -1);
                        handled = true;
                        break;
                    case HOTKEY_ID_MOVE_DOWN:
                        MoveWindowRelative(0, 1);
                        handled = true;
                        break;
                }
            }
            return IntPtr.Zero;
        }

        public void ExecuteCaptureAndOcr()
        {
            if (DataContext is OverlayViewModel vm)
            {
                _ = vm.CaptureAndOcrAsync(
                    hideWindow: () => Dispatcher.Invoke(Hide),
                    showWindow: () => Dispatcher.Invoke(() =>
                    {
                        Show();
                        Topmost = true;
                        Activate();
                        InputBox.Focus();
                    })
                );
            }
        }

        public void ExecuteSolveScreen()
        {
            if (DataContext is OverlayViewModel vm)
            {
                _ = vm.SolveScreenAsync(
                    hideWindow: () => Dispatcher.Invoke(Hide),
                    showWindow: () => Dispatcher.Invoke(() =>
                    {
                        Show();
                        Topmost = true;
                        Activate();
                    })
                );
            }
        }

        public void PerformReset()
        {
            if (DataContext is OverlayViewModel vm)
            {
                vm.Reset();
            }
            if (!IsVisible)
            {
                Show();
            }
            Topmost = true;
            Activate();
            InputBox.Focus();
        }

        public void ToggleOverlay()
        {
            if (IsVisible)
            {
                Hide();
            }
            else
            {
                Show();
                Topmost = true;
                Activate();
                InputBox.Focus();
            }
        }

        public void CenterAndShowOverlay()
        {
            double screenWidth = SystemParameters.WorkArea.Width;
            double screenHeight = SystemParameters.WorkArea.Height;

            Left = Math.Max(0, (screenWidth - Width) / 2);
            Top = Math.Max(0, (screenHeight - Height) / 3);

            Show();
            Topmost = true;
            Activate();
            InputBox.Focus();
        }

        public void MoveWindowRelative(int dx, int dy)
        {
            Dispatcher.Invoke(() =>
            {
                if (!IsVisible) Show();

                double screenWidth = SystemParameters.WorkArea.Width;
                double screenHeight = SystemParameters.WorkArea.Height;

                double newLeft = Left + (dx * MoveStep);
                double newTop = Top + (dy * MoveStep);

                Left = Math.Clamp(newLeft, 0, Math.Max(0, screenWidth - Width));
                Top = Math.Clamp(newTop, 0, Math.Max(0, screenHeight - Height));
            });
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left)
            {
                DragMove();
            }
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            // Pressing Esc hides the overlay
            if (e.Key == Key.Escape)
            {
                Hide();
                e.Handled = true;
                return;
            }

            // In-window Ctrl+R triggers Reset
            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control && e.Key == Key.R)
            {
                PerformReset();
                e.Handled = true;
                return;
            }

            // In-window Ctrl+H triggers OCR
            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control && e.Key == Key.H)
            {
                ExecuteCaptureAndOcr();
                e.Handled = true;
                return;
            }

            // In-window Ctrl+Enter triggers Solve Screen
            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control && e.Key == Key.Enter)
            {
                ExecuteSolveScreen();
                e.Handled = true;
                return;
            }
        }

        private void InputBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // In-window Ctrl+Enter triggers Solve Screen from textbox
            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control && e.Key == Key.Enter)
            {
                ExecuteSolveScreen();
                e.Handled = true;
                return;
            }

            // In-window Ctrl+H triggers OCR from textbox
            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control && e.Key == Key.H)
            {
                ExecuteCaptureAndOcr();
                e.Handled = true;
                return;
            }

            // In-window Ctrl+R triggers Reset from textbox
            if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control && e.Key == Key.R)
            {
                PerformReset();
                e.Handled = true;
                return;
            }

            // Pressing regular Enter (without Shift or Ctrl) sends prompt
            if (e.Key == Key.Enter && !Keyboard.IsKeyDown(Key.LeftShift) && !Keyboard.IsKeyDown(Key.RightShift) && !Keyboard.IsKeyDown(Key.LeftCtrl) && !Keyboard.IsKeyDown(Key.RightCtrl))
            {
                e.Handled = true;
                if (DataContext is OverlayViewModel vm && vm.SendCommand.CanExecute(null))
                {
                    vm.SendCommand.Execute(null);
                }
            }
        }

        private void OcrButton_Click(object sender, RoutedEventArgs e)
        {
            ExecuteCaptureAndOcr();
        }

        private void SolveButton_Click(object sender, RoutedEventArgs e)
        {
            ExecuteSolveScreen();
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            PerformReset();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Hide();
        }
    }
}
