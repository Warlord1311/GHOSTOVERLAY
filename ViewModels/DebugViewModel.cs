using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiffPlex;
using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;
using GhostOverlay.Windows.Models;
using GhostOverlay.Windows.Services;

namespace GhostOverlay.Windows.ViewModels
{
    public class DiffLineModel
    {
        public string Text { get; set; } = string.Empty;
        public ChangeType Type { get; set; } = ChangeType.Unchanged;
        public bool IsInserted => Type == ChangeType.Inserted;
        public bool IsDeleted => Type == ChangeType.Deleted;
        public bool IsModified => Type == ChangeType.Modified;
    }

    public partial class DebugViewModel : ObservableObject
    {
        private readonly MainViewModel _mainVM;
        private readonly IScreenCaptureService _screenCaptureService;
        private readonly ILlmService _llmService;
        private readonly ISideBySideDiffBuilder _diffBuilder;

        [ObservableProperty]
        private string _oldCode = string.Empty;

        [ObservableProperty]
        private string _newCode = string.Empty;

        [ObservableProperty]
        private string _problemStatement = string.Empty;

        [ObservableProperty]
        private ObservableCollection<string> _thoughts = new();

        [ObservableProperty]
        private string _timeComplexity = "O(1)";

        [ObservableProperty]
        private string _spaceComplexity = "O(1)";

        [ObservableProperty]
        private bool _isProcessing = false;

        [ObservableProperty]
        private ObservableCollection<ScreenshotItemModel> _extraScreenshots = new();

        [ObservableProperty]
        private ObservableCollection<DiffLineModel> _oldDiffLines = new();

        [ObservableProperty]
        private ObservableCollection<DiffLineModel> _newDiffLines = new();

        public DebugViewModel(MainViewModel mainVM, IScreenCaptureService screenCaptureService, ILlmService llmService)
        {
            _mainVM = mainVM;
            _screenCaptureService = screenCaptureService;
            _llmService = llmService;
            _diffBuilder = new SideBySideDiffBuilder(new Differ());
        }

        public void Initialize(string currentCode, string problemStatement)
        {
            OldCode = currentCode;
            NewCode = currentCode;
            ProblemStatement = problemStatement;
            Thoughts.Clear();
            Thoughts.Add("Ready to debug. Take additional screenshots (Ctrl+Shift+H) of the error or requirements and click Debug.");
            RebuildDiff();
        }

        [RelayCommand]
        public async Task CaptureExtraScreenshotAsync()
        {
            try
            {
                var item = await _screenCaptureService.CaptureScreenAsync(isExtra: true);
                ExtraScreenshots.Clear();
                foreach (var s in _screenCaptureService.ExtraScreenshotQueue)
                {
                    ExtraScreenshots.Add(s);
                }
            }
            catch { }
        }

        [RelayCommand]
        public async Task DeleteExtraScreenshotAsync(ScreenshotItemModel item)
        {
            if (item == null) return;
            await _screenCaptureService.DeleteScreenshotAsync(item.FilePath);
            ExtraScreenshots.Remove(item);
        }

        [RelayCommand]
        public async Task RunDebugAsync()
        {
            if (ExtraScreenshots.Count == 0)
            {
                _mainVM.QueueVM.ShowToast("No Extra Screenshots", "Capture an error screenshot first.", "Neutral");
                return;
            }

            try
            {
                IsProcessing = true;
                var paths = ExtraScreenshots.Select(x => x.FilePath).ToList();
                var problemInfo = new ProblemStatementData { ProblemStatement = ProblemStatement };

                var debugResult = await _llmService.DebugSolutionWithImagesAsync(problemInfo, OldCode, paths);

                NewCode = debugResult.NewCode;
                TimeComplexity = debugResult.TimeComplexity;
                SpaceComplexity = debugResult.SpaceComplexity;

                Thoughts.Clear();
                foreach (var t in debugResult.Thoughts)
                {
                    Thoughts.Add(t);
                }

                RebuildDiff();
                _mainVM.QueueVM.ShowToast("Debug Complete", "Generated side-by-side code diff.", "Success");
            }
            catch (Exception ex)
            {
                _mainVM.QueueVM.ShowToast("Debug Failed", ex.Message, "Error");
            }
            finally
            {
                IsProcessing = false;
            }
        }

        private void RebuildDiff()
        {
            var diff = _diffBuilder.BuildDiffModel(OldCode ?? "", NewCode ?? "");

            OldDiffLines.Clear();
            foreach (var line in diff.OldText.Lines)
            {
                OldDiffLines.Add(new DiffLineModel { Text = line.Text, Type = line.Type });
            }

            NewDiffLines.Clear();
            foreach (var line in diff.NewText.Lines)
            {
                NewDiffLines.Add(new DiffLineModel { Text = line.Text, Type = line.Type });
            }
        }

        [RelayCommand]
        public void BackToSolutions()
        {
            _mainVM.NavigateToSolutions();
        }
    }
}
