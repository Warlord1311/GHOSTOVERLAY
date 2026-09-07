using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage;

namespace GhostOverlay.Windows.Services
{
    public class OcrService : IOcrService
    {
        private OcrEngine? _ocrEngine;

        public OcrService()
        {
            try
            {
                _ocrEngine = OcrEngine.TryCreateFromUserProfileLanguages() 
                             ?? OcrEngine.TryCreateFromLanguage(new global::Windows.Globalization.Language("en-US"));
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[GhostOverlay] Warning initializing Windows Media OCR: {ex.Message}");
            }
        }

        public async Task<string> ExtractTextFromImageAsync(string imagePath)
        {
            if (!File.Exists(imagePath)) return string.Empty;

            try
            {
                if (_ocrEngine == null)
                {
                    _ocrEngine = OcrEngine.TryCreateFromUserProfileLanguages() 
                                 ?? OcrEngine.TryCreateFromLanguage(new global::Windows.Globalization.Language("en-US"));
                }

                if (_ocrEngine == null)
                {
                    return "[OCR Engine not available on this system. Make sure Windows English Language Pack OCR is installed.]";
                }

                StorageFile file = await StorageFile.GetFileFromPathAsync(Path.GetFullPath(imagePath));
                using var stream = await file.OpenAsync(FileAccessMode.Read);
                var decoder = await BitmapDecoder.CreateAsync(stream);
                using var softwareBitmap = await decoder.GetSoftwareBitmapAsync();

                var ocrResult = await _ocrEngine.RecognizeAsync(softwareBitmap);
                var sb = new StringBuilder();

                foreach (var line in ocrResult.Lines)
                {
                    sb.AppendLine(line.Text);
                }

                string extracted = sb.ToString().Trim();
                return NormalizeOcrText(extracted);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[GhostOverlay] OCR extraction error: {ex.Message}");
                return string.Empty;
            }
        }

        public string NormalizeOcrText(string rawText)
        {
            if (string.IsNullOrWhiteSpace(rawText)) return string.Empty;

            var lines = rawText.Split('\n');
            var result = new StringBuilder();

            foreach (var originalLine in lines)
            {
                var line = originalLine;
                var trimmed = line.TrimStart();

                // Option A
                if (Regex.IsMatch(trimmed, @"^[A@4Ä][^a-zA-Z\s]{0,2}\s"))
                {
                    line = Regex.Replace(line, @"^(\s*)[A@4Ä][^a-zA-Z\s]{0,2}\s*", "$1A) ");
                }
                // Option B
                else if (Regex.IsMatch(line, @"^\s*(8|[|l1][Bb]|B[\)}\]>]|IB)\s"))
                {
                    line = Regex.Replace(line, @"^\s*(8|[|l1][Bb]|B[\)}\]>]|IB)\s*", "B) ");
                }
                // Option C
                else if (Regex.IsMatch(line, @"^\s*[\(©]?[Cc][\)\]}>]\s"))
                {
                    line = Regex.Replace(line, @"^\s*[\(©]?[Cc][\)\]}>]\s*", "C) ");
                }
                // Option D
                else if (Regex.IsMatch(line, @"^\s*(®|[D0Ø][\)\]}>]|[|l][Dd])\s"))
                {
                    line = Regex.Replace(line, @"^\s*(®|[D0Ø][\)\]}>]|[|l][Dd])\s*", "D) ");
                }

                result.AppendLine(line);
            }

            return result.ToString().Trim();
        }

        public string NormalizeLatexDelimiters(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;

            // Convert block math \[...\] to $$...$$
            text = Regex.Replace(text, @"\\\[([\s\S]*?)\\\]", "$$$$$1$$$$");
            // Convert inline math \(...\) to $...$
            text = Regex.Replace(text, @"\\\(([\s\S]*?)\\\)", "$$$1$$");

            return text;
        }
    }
}
