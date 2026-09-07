using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GhostOverlay.Windows.Models;
using GhostOverlay.Windows.Services;

namespace GhostOverlay.Windows.ViewModels
{
    public partial class QueueViewModel : ObservableObject
    {
        private readonly MainViewModel _mainVM;
        private readonly IScreenCaptureService _screenCaptureService;
        private readonly IOcrService _ocrService;
        private readonly ILlmService _llmService;
        private readonly IAudioService _audioService;
        private readonly ISettingsService _settingsService;

        private CancellationTokenSource? _chatCts;

        [ObservableProperty]
        private ObservableCollection<ScreenshotItemModel> _screenshots = new();

        [ObservableProperty]
        private ObservableCollection<ChatMessageModel> _chatMessages = new();

        [ObservableProperty]
        private string _chatInput = string.Empty;

        [ObservableProperty]
        private bool _isChatOpen = false;

        [ObservableProperty]
        private bool _isSettingsOpen = false;

        [ObservableProperty]
        private bool _isProcessing = false;

        [ObservableProperty]
        private bool _isRecording = false;

        [ObservableProperty]
        private bool _isToastVisible = false;

        [ObservableProperty]
        private string _toastTitle = string.Empty;

        [ObservableProperty]
        private string _toastDescription = string.Empty;

        [ObservableProperty]
        private string _toastVariant = "Neutral"; // "Success", "Error", "Neutral"

        // Model Selector Properties
        [ObservableProperty]
        private LlmProvider _selectedProvider = LlmProvider.Ollama;

        [ObservableProperty]
        private string _selectedOllamaModel = "llama3.2";

        [ObservableProperty]
        private string _ollamaUrl = "http://localhost:11434";

        [ObservableProperty]
        private string _geminiApiKey = string.Empty;

        [ObservableProperty]
        private ObservableCollection<string> _availableOllamaModels = new();

        [ObservableProperty]
        private string _connectionStatusText = "Ready";

        [ObservableProperty]
        private string _connectionStatusColor = "#64748B";

        public QueueViewModel(
            MainViewModel mainVM,
            IScreenCaptureService screenCaptureService,
            IOcrService ocrService,
            ILlmService llmService,
            IAudioService audioService,
            ISettingsService settingsService)
        {
            _mainVM = mainVM;
            _screenCaptureService = screenCaptureService;
            _ocrService = ocrService;
            _llmService = llmService;
            _audioService = audioService;
            _settingsService = settingsService;

            // Initialize Model Selector state from service
            SelectedProvider = _llmService.Config.Provider;
            SelectedOllamaModel = _llmService.Config.OllamaModel;
            OllamaUrl = _llmService.Config.OllamaUrl;
            GeminiApiKey = _llmService.Config.GeminiApiKey;

            _audioService.ErrorOccurred += (err) => ShowToast("Audio Error", err, "Error");

            _ = LoadOllamaModelsAsync();
        }

        public async Task LoadOllamaModelsAsync()
        {
            try
            {
                var models = await _llmService.GetAvailableOllamaModelsAsync();
                AvailableOllamaModels.Clear();
                foreach (var m in models)
                {
                    AvailableOllamaModels.Add(m);
                }
                if (AvailableOllamaModels.Count > 0 && !AvailableOllamaModels.Contains(SelectedOllamaModel))
                {
                    SelectedOllamaModel = AvailableOllamaModels[0];
                }
            }
            catch { }
        }

        public void ShowToast(string title, string description, string variant = "Neutral")
        {
            ToastTitle = title;
            ToastDescription = description;
            ToastVariant = variant;
            IsToastVisible = true;

            Task.Delay(3500).ContinueWith(_ =>
            {
                Application.Current.Dispatcher.Invoke(() => IsToastVisible = false);
            });
        }

        [RelayCommand]
        public async Task CaptureAndOcrAsync()
        {
            try
            {
                IsProcessing = true;
                ShowToast("Capturing Screen...", "Performing OCR extraction.", "Neutral");

                var item = await _screenCaptureService.CaptureScreenAsync(isExtra: false);
                Screenshots.Clear();
                foreach (var s in _screenCaptureService.ScreenshotQueue)
                {
                    Screenshots.Add(s);
                }

                string extractedText = await _ocrService.ExtractTextFromImageAsync(item.FilePath);

                if (!string.IsNullOrWhiteSpace(extractedText))
                {
                    IsChatOpen = true;
                    ChatInput = string.IsNullOrWhiteSpace(ChatInput) ? extractedText : $"{ChatInput}\n{extractedText}";
                    ShowToast("OCR Complete", $"Extracted {extractedText.Length} characters.", "Success");
                }
                else
                {
                    ShowToast("OCR Result", "No readable text found in capture.", "Neutral");
                }
            }
            catch (Exception ex)
            {
                ShowToast("Capture Failed", ex.Message, "Error");
            }
            finally
            {
                IsProcessing = false;
            }
        }

        [RelayCommand]
        public async Task ProcessSolveAsync()
        {
            if (Screenshots.Count == 0 && string.IsNullOrWhiteSpace(ChatInput))
            {
                ShowToast("No Input", "Take a screenshot (Ctrl+Shift+H) or enter a query.", "Neutral");
                return;
            }

            try
            {
                IsProcessing = true;
                _mainVM.NavigateToSolutions();

                var problemInfo = new ProblemStatementData
                {
                    ProblemStatement = string.IsNullOrWhiteSpace(ChatInput) ? "Extracted from screen context" : ChatInput
                };

                var solution = await _llmService.GenerateSolutionAsync(problemInfo);
                _mainVM.SolutionsVM.SetSolution(solution.Solution, problemInfo.ProblemStatement);
            }
            catch (Exception ex)
            {
                ShowToast("Solve Failed", ex.Message, "Error");
                _mainVM.NavigateToQueue();
            }
            finally
            {
                IsProcessing = false;
            }
        }

        [RelayCommand]
        public async Task SendMessageAsync()
        {
            if (string.IsNullOrWhiteSpace(ChatInput)) return;

            if (ChatInput.Trim().Equals("/clear", StringComparison.OrdinalIgnoreCase))
            {
                ChatMessages.Clear();
                ChatInput = string.Empty;
                ShowToast("Memory Cleared", "Started a fresh session.", "Neutral");
                return;
            }

            string userMsg = ChatInput.Trim();
            ChatInput = string.Empty;

            ChatMessages.Add(new ChatMessageModel { Role = "user", Text = userMsg });
            var assistantMsg = new ChatMessageModel { Role = "gemini", Text = string.Empty };
            ChatMessages.Add(assistantMsg);

            IsProcessing = true;
            _chatCts = new CancellationTokenSource();

            try
            {
                await foreach (var token in _llmService.StreamChatAsync(userMsg, new System.Collections.Generic.List<ChatMessageModel>(ChatMessages), _chatCts.Token))
                {
                    assistantMsg.Text += token;
                    // Trigger property notification for dynamic binding
                    int idx = ChatMessages.IndexOf(assistantMsg);
                    if (idx >= 0)
                    {
                        ChatMessages[idx] = new ChatMessageModel { Role = "gemini", Text = assistantMsg.Text };
                        assistantMsg = ChatMessages[idx];
                    }
                }
            }
            catch (Exception ex)
            {
                assistantMsg.Text += $"\n[Error: {ex.Message}]";
            }
            finally
            {
                IsProcessing = false;
                _chatCts = null;
            }
        }

        [RelayCommand]
        public async Task ToggleVoiceInputAsync()
        {
            if (IsRecording)
            {
                _audioService.StopRecording();
                IsRecording = false;

                string audioBase64 = await _audioService.GetRecordedAudioBase64Async();
                if (!string.IsNullOrEmpty(audioBase64))
                {
                    ShowToast("Audio Captured", "Processing voice command...", "Neutral");
                }
            }
            else
            {
                _audioService.StartRecording();
                IsRecording = true;
                ShowToast("Listening...", "Speak now. Click again to process.", "Neutral");
            }
        }

        [RelayCommand]
        public void ToggleChat()
        {
            IsChatOpen = !IsChatOpen;
        }

        [RelayCommand]
        public void ToggleSettings()
        {
            IsSettingsOpen = !IsSettingsOpen;
        }

        [RelayCommand]
        public void StartSnip()
        {
            _mainVM.RequestSnipping();
        }

        [RelayCommand]
        public async Task DeleteScreenshotAsync(ScreenshotItemModel item)
        {
            if (item == null) return;
            await _screenCaptureService.DeleteScreenshotAsync(item.FilePath);
            Screenshots.Remove(item);
        }

        [RelayCommand]
        public async Task TestLlmConnectionAsync()
        {
            ConnectionStatusText = "Testing...";
            ConnectionStatusColor = "#F59E0B";

            bool success = await _llmService.TestConnectionAsync();
            if (success)
            {
                ConnectionStatusText = "Connected successfully";
                ConnectionStatusColor = "#10B981";
            }
            else
            {
                ConnectionStatusText = "Connection failed";
                ConnectionStatusColor = "#EF4444";
            }
        }

        [RelayCommand]
        public void ApplyModelSettings()
        {
            _llmService.SwitchProvider(SelectedProvider, SelectedOllamaModel, GeminiApiKey, OllamaUrl);
            _settingsService.SaveConfig(_llmService.Config);
            ShowToast("Settings Saved", $"Active model: {(_llmService.Config.Provider == LlmProvider.Ollama ? SelectedOllamaModel : "Gemini")}", "Success");
            IsSettingsOpen = false;
            IsChatOpen = true;
        }

        public void ResetAll()
        {
            _chatCts?.Cancel();
            _screenCaptureService.ClearQueues();
            Screenshots.Clear();
            ChatMessages.Clear();
            ChatInput = string.Empty;
            IsProcessing = false;
            ShowToast("Reset Complete", "All queues and states cleared.", "Neutral");
        }
    }
}
