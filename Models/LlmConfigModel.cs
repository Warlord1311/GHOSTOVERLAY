using System.Text.Json.Serialization;

namespace GhostOverlay.Windows.Models
{
    public enum LlmProvider
    {
        Ollama,
        Gemini
    }

    public class LlmConfigModel
    {
        [JsonPropertyName("provider")]
        public LlmProvider Provider { get; set; } = LlmProvider.Ollama;

        [JsonPropertyName("ollama_url")]
        public string OllamaUrl { get; set; } = "http://localhost:11434";

        [JsonPropertyName("ollama_model")]
        public string OllamaModel { get; set; } = "llama3.2";

        [JsonPropertyName("gemini_api_key")]
        public string GeminiApiKey { get; set; } = string.Empty;

        [JsonPropertyName("gemini_model")]
        public string GeminiModel { get; set; } = "gemini-2.0-flash";

        [JsonPropertyName("temperature")]
        public double Temperature { get; set; } = 0.7;

        [JsonPropertyName("max_tokens")]
        public int MaxTokens { get; set; } = 2048;

        [JsonPropertyName("stealth_mode")]
        public bool StealthMode { get; set; } = true;
    }
}
