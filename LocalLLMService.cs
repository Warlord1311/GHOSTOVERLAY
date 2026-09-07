using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace GhostOverlay
{
    public class LocalLLMService
    {
        private static readonly HttpClient client = new HttpClient { Timeout = TimeSpan.FromMinutes(2) };
        private const string OllamaUrl = "http://localhost:11434/api/generate";

        public async Task<string> GetOverlayResponseAsync(string prompt, CancellationToken cancellationToken = default)
        {
            var requestData = new
            {
                model = "qwen2.5:3b",
                prompt = prompt,
                stream = false
            };

            var jsonContent = new StringContent(
                JsonSerializer.Serialize(requestData),
                Encoding.UTF8,
                "application/json"
            );

            try
            {
                HttpResponseMessage response = await client.PostAsync(OllamaUrl, jsonContent, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    string jsonResponse = await response.Content.ReadAsStringAsync(cancellationToken);
                    using var doc = JsonDocument.Parse(jsonResponse);
                    return doc.RootElement.GetProperty("response").GetString() ?? string.Empty;
                }
                return $"Ollama returned status code: {response.StatusCode}";
            }
            catch (OperationCanceledException)
            {
                return "Request reset / cancelled.";
            }
            catch (Exception ex)
            {
                return $"Error connecting to local LLM: {ex.Message}";
            }
        }
    }
}
