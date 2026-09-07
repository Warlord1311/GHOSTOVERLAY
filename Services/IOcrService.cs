using System.Threading.Tasks;

namespace GhostOverlay.Windows.Services
{
    public interface IOcrService
    {
        Task<string> ExtractTextFromImageAsync(string imagePath);
        string NormalizeOcrText(string rawText);
        string NormalizeLatexDelimiters(string text);
    }
}
