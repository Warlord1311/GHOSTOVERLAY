using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using GhostOverlay.Windows.Models;

namespace GhostOverlay.Windows.Services
{
    public interface ILlmService
    {
        LlmConfigModel Config { get; set; }

        Task<bool> TestConnectionAsync();
        Task<List<string>> GetAvailableOllamaModelsAsync();
        void SwitchProvider(LlmProvider provider, string? model = null, string? apiKey = null, string? url = null);

        Task<SolutionContainer> GenerateSolutionAsync(ProblemStatementData problemInfo);
        Task<DebugSolutionResult> DebugSolutionWithImagesAsync(ProblemStatementData problemInfo, string currentCode, List<string> imagePaths);
        Task<AnalysisResult> AnalyzeImageAsync(string imagePath);
        Task<string> ChatAsync(string message, List<ChatMessageModel> history);
        IAsyncEnumerable<string> StreamChatAsync(string message, List<ChatMessageModel> history, CancellationToken cancellationToken = default);
    }
}
