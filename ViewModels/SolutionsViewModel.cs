using System;
using System.Threading.Tasks;
using System.Windows;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GhostOverlay.Windows.Models;
using GhostOverlay.Windows.Services;

namespace GhostOverlay.Windows.ViewModels
{
    public partial class SolutionsViewModel : ObservableObject
    {
        private readonly MainViewModel _mainVM;
        private readonly ILlmService _llmService;

        [ObservableProperty]
        private string _problemStatement = string.Empty;

        [ObservableProperty]
        private string _solutionCode = string.Empty;

        [ObservableProperty]
        private string _reasoning = string.Empty;

        [ObservableProperty]
        private bool _isLoading = false;

        [ObservableProperty]
        private bool _isCopied = false;

        public SolutionsViewModel(MainViewModel mainVM, ILlmService llmService)
        {
            _mainVM = mainVM;
            _llmService = llmService;
        }

        public void SetSolution(SolutionData solution, string originalProblem)
        {
            ProblemStatement = !string.IsNullOrWhiteSpace(solution.ProblemStatement) 
                ? solution.ProblemStatement 
                : originalProblem;

            SolutionCode = solution.Code;
            Reasoning = solution.Reasoning;
            IsLoading = false;
        }

        [RelayCommand]
        public void BackToQueue()
        {
            _mainVM.NavigateToQueue();
        }

        [RelayCommand]
        public void NavigateToDebug()
        {
            _mainVM.DebugVM.Initialize(SolutionCode, ProblemStatement);
            _mainVM.NavigateToDebug();
        }

        [RelayCommand]
        public async Task CopyCodeAsync()
        {
            if (string.IsNullOrEmpty(SolutionCode)) return;

            Clipboard.SetText(SolutionCode);
            IsCopied = true;
            await Task.Delay(2000);
            IsCopied = false;
        }
    }
}
