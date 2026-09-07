using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GhostOverlay.Windows.Models;
using GhostOverlay.Windows.Services;

namespace GhostOverlay.Windows.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly IScreenCaptureService _screenCaptureService;
        private readonly IOcrService _ocrService;
        private readonly ILlmService _llmService;
        private readonly IHotkeyService _hotkeyService;
        private readonly IAudioService _audioService;
        private readonly ISettingsService _settingsService;

        [ObservableProperty]
        private ObservableObject _currentViewModel;

        [ObservableProperty]
        private bool _isStealthMode = true;

        [ObservableProperty]
        private bool _isClickThrough = false;

        public QueueViewModel QueueVM { get; }
        public SolutionsViewModel SolutionsVM { get; }
        public DebugViewModel DebugVM { get; }

        public event Action? ToggleVisibilityRequested;
        public event Action? CenterWindowRequested;
        public event Action<int, int>? MoveWindowRequested;
        public event Action<bool>? StealthModeChanged;
        public event Action<bool>? ClickThroughChanged;
        public event Action? SnippingRequested;

        public MainViewModel(
            IScreenCaptureService screenCaptureService,
            IOcrService ocrService,
            ILlmService llmService,
            IHotkeyService hotkeyService,
            IAudioService audioService,
            ISettingsService settingsService)
        {
            _screenCaptureService = screenCaptureService;
            _ocrService = ocrService;
            _llmService = llmService;
            _hotkeyService = hotkeyService;
            _audioService = audioService;
            _settingsService = settingsService;

            // Load settings
            var config = _settingsService.LoadConfig();
            _llmService.Config = config;
            _isStealthMode = config.StealthMode;

            // Instantiate Sub-ViewModels
            QueueVM = new QueueViewModel(this, _screenCaptureService, _ocrService, _llmService, _audioService, _settingsService);
            SolutionsVM = new SolutionsViewModel(this, _llmService);
            DebugVM = new DebugViewModel(this, _screenCaptureService, _llmService);

            _currentViewModel = QueueVM;

            // Wire Hotkeys
            _hotkeyService.HotkeyTriggered += OnHotkeyTriggered;
        }

        public void NavigateToQueue() => CurrentViewModel = QueueVM;
        public void NavigateToSolutions() => CurrentViewModel = SolutionsVM;
        public void NavigateToDebug() => CurrentViewModel = DebugVM;

        public void RequestSnipping()
        {
            SnippingRequested?.Invoke();
        }

        public void RegisterHotkeys(IntPtr hwnd)
        {
            _hotkeyService.RegisterGlobalHotkeys(hwnd);
        }

        public void HandleHotkey(int id)
        {
            _hotkeyService.HandleHotKeyMessage(id);
        }

        private async void OnHotkeyTriggered(HotkeyAction action)
        {
            Debug.WriteLine($"[GhostOverlay] Hotkey triggered: {action}");

            switch (action)
            {
                case HotkeyAction.ShowWindow:
                    CenterWindowRequested?.Invoke();
                    break;

                case HotkeyAction.ToggleWindow:
                    ToggleVisibilityRequested?.Invoke();
                    break;

                case HotkeyAction.OcrCapture:
                    await QueueVM.CaptureAndOcrAsync();
                    break;

                case HotkeyAction.ProcessSolution:
                    await QueueVM.ProcessSolveAsync();
                    break;

                case HotkeyAction.ResetState:
                    QueueVM.ResetAll();
                    NavigateToQueue();
                    break;

                case HotkeyAction.MoveLeft:
                    MoveWindowRequested?.Invoke(-1, 0);
                    break;

                case HotkeyAction.MoveRight:
                    MoveWindowRequested?.Invoke(1, 0);
                    break;

                case HotkeyAction.MoveUp:
                    MoveWindowRequested?.Invoke(0, -1);
                    break;

                case HotkeyAction.MoveDown:
                    MoveWindowRequested?.Invoke(0, 1);
                    break;
            }
        }

        [RelayCommand]
        public void ToggleStealth()
        {
            IsStealthMode = !IsStealthMode;
            _llmService.Config.StealthMode = IsStealthMode;
            _settingsService.SaveConfig(_llmService.Config);
            StealthModeChanged?.Invoke(IsStealthMode);
        }

        [RelayCommand]
        public void ToggleClickThrough()
        {
            IsClickThrough = !IsClickThrough;
            ClickThroughChanged?.Invoke(IsClickThrough);
        }

        [RelayCommand]
        public void Quit()
        {
            Application.Current.Shutdown();
        }
    }
}
