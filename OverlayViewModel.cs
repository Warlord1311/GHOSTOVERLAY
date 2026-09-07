using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using GhostOverlay.Windows.Services;

namespace GhostOverlay
{
    public class OverlayViewModel : INotifyPropertyChanged
    {
        private readonly LocalLLMService _llmService;
        private readonly ScreenCaptureService _screenCaptureService;
        private readonly OcrService _ocrService;

        private string _inputText = string.Empty;
        private string _outputText = "Ready. Ask me anything or press Ctrl+Shift+H to OCR, Ctrl+Enter to Solve Screen.";
        private bool _isNotLoading = true;
        private CancellationTokenSource? _cts;

        public OverlayViewModel()
        {
            _llmService = new LocalLLMService();
            _screenCaptureService = new ScreenCaptureService();
            _ocrService = new OcrService();

            SendCommand = new RelayCommand(async _ => await SubmitPromptAsync(), _ => CanSubmit());
            ResetCommand = new RelayCommand(_ => { Reset(); return Task.CompletedTask; });
            CaptureOcrCommand = new RelayCommand(async _ => await CaptureAndOcrAsync(), _ => IsNotLoading);
            SolveScreenCommand = new RelayCommand(async _ => await SolveScreenAsync(), _ => IsNotLoading);
        }

        public string InputText
        {
            get => _inputText;
            set
            {
                if (_inputText != value)
                {
                    _inputText = value;
                    OnPropertyChanged();
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public string OutputText
        {
            get => _outputText;
            set
            {
                if (_outputText != value)
                {
                    _outputText = value;
                    OnPropertyChanged();
                }
            }
        }

        public bool IsNotLoading
        {
            get => _isNotLoading;
            set
            {
                if (_isNotLoading != value)
                {
                    _isNotLoading = value;
                    OnPropertyChanged();
                    CommandManager.InvalidateRequerySuggested();
                }
            }
        }

        public ICommand SendCommand { get; }
        public ICommand ResetCommand { get; }
        public ICommand CaptureOcrCommand { get; }
        public ICommand SolveScreenCommand { get; }

        private bool CanSubmit()
        {
            return IsNotLoading && !string.IsNullOrWhiteSpace(InputText);
        }

        public async Task CaptureAndOcrAsync(Action? hideWindow = null, Action? showWindow = null)
        {
            if (!IsNotLoading) return;

            IsNotLoading = false;
            OutputText = "Capturing screen and performing OCR...";

            try
            {
                var screenshot = await _screenCaptureService.CaptureScreenAsync(
                    isExtra: false,
                    onBeforeCapture: hideWindow,
                    onAfterCapture: showWindow
                );

                string extractedText = await _ocrService.ExtractTextFromImageAsync(screenshot.FilePath);

                Application.Current?.Dispatcher.Invoke(() =>
                {
                    if (!string.IsNullOrWhiteSpace(extractedText))
                    {
                        InputText = string.IsNullOrWhiteSpace(InputText) ? extractedText : $"{InputText}\n{extractedText}";
                        OutputText = $"✅ OCR Extracted {extractedText.Length} characters. Press Send or Enter to solve.";
                    }
                    else
                    {
                        OutputText = "⚠️ Screenshot captured, but no text was detected.";
                    }
                });
            }
            catch (Exception ex)
            {
                Application.Current?.Dispatcher.Invoke(() =>
                {
                    OutputText = $"❌ Capture/OCR error: {ex.Message}";
                });
            }
            finally
            {
                Application.Current?.Dispatcher.Invoke(() =>
                {
                    IsNotLoading = true;
                });
            }
        }

        public async Task SolveScreenAsync(Action? hideWindow = null, Action? showWindow = null)
        {
            if (!IsNotLoading) return;

            IsNotLoading = false;
            OutputText = "Scanning screen to solve...";

            try
            {
                var screenshot = await _screenCaptureService.CaptureScreenAsync(
                    isExtra: false,
                    onBeforeCapture: hideWindow,
                    onAfterCapture: showWindow
                );

                string extractedText = await _ocrService.ExtractTextFromImageAsync(screenshot.FilePath);
                string queryPrompt = !string.IsNullOrWhiteSpace(extractedText) 
                    ? extractedText 
                    : (!string.IsNullOrWhiteSpace(InputText) ? InputText : "Please solve the problem shown on the screen.");

                Application.Current?.Dispatcher.Invoke(() =>
                {
                    InputText = string.Empty;
                    OutputText = "Analyzing problem and generating solution...";
                });

                _cts?.Cancel();
                _cts = new CancellationTokenSource();
                var token = _cts.Token;

                string systemPrompt = "You are an expert AI assistant. Solve the following question clearly and concisely with step-by-step reasoning and code if applicable:\n\n" + queryPrompt;

                string response = await _llmService.GetOverlayResponseAsync(systemPrompt, token);

                if (!token.IsCancellationRequested)
                {
                    Application.Current?.Dispatcher.Invoke(() =>
                    {
                        OutputText = response;
                    });
                }
            }
            catch (Exception ex)
            {
                Application.Current?.Dispatcher.Invoke(() =>
                {
                    OutputText = $"❌ Solve error: {ex.Message}";
                });
            }
            finally
            {
                Application.Current?.Dispatcher.Invoke(() =>
                {
                    IsNotLoading = true;
                });
            }
        }

        public async Task SubmitPromptAsync()
        {
            if (!CanSubmit()) return;

            var prompt = InputText.Trim();
            InputText = string.Empty;

            // Handle text-based reset commands
            if (prompt.Equals("/clear", StringComparison.OrdinalIgnoreCase) || 
                prompt.Equals("/reset", StringComparison.OrdinalIgnoreCase))
            {
                Reset();
                return;
            }

            _cts?.Cancel();
            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            IsNotLoading = false;
            OutputText = "Thinking...";

            try
            {
                string response = await _llmService.GetOverlayResponseAsync(prompt, token);

                if (!token.IsCancellationRequested)
                {
                    Application.Current?.Dispatcher.Invoke(() =>
                    {
                        OutputText = response;
                    });
                }
            }
            finally
            {
                Application.Current?.Dispatcher.Invoke(() =>
                {
                    IsNotLoading = true;
                });
            }
        }

        public void Reset()
        {
            try
            {
                _cts?.Cancel();
                _cts?.Dispose();
                _cts = null;
            }
            catch { }

            Application.Current?.Dispatcher.Invoke(() =>
            {
                InputText = string.Empty;
                OutputText = "Ready. Ask me anything or press Ctrl+Shift+H to OCR, Ctrl+Enter to Solve Screen.";
                IsNotLoading = true;
                CommandManager.InvalidateRequerySuggested();
            });
        }

        public event PropertyChangedEventHandler? PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }

    // A standard helper class to bind methods to XAML Buttons
    public class RelayCommand : ICommand
    {
        private readonly Func<object?, Task> _execute;
        private readonly Predicate<object?>? _canExecute;

        public RelayCommand(Func<object?, Task> execute, Predicate<object?>? canExecute = null)
        {
            _execute = execute;
            _canExecute = canExecute;
        }

        public bool CanExecute(object? parameter) => _canExecute == null || _canExecute(parameter);
        public void Execute(object? parameter) => _execute(parameter).ConfigureAwait(false);
        
        public event EventHandler? CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }
    }
}
