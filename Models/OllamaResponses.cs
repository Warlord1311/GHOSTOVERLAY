using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GhostOverlay.Windows.Models
{
    public class OllamaGenerateRequest
    {
        [JsonPropertyName("model")]
        public string Model { get; set; } = string.Empty;

        [JsonPropertyName("prompt")]
        public string Prompt { get; set; } = string.Empty;

        [JsonPropertyName("stream")]
        public bool Stream { get; set; } = false;

        [JsonPropertyName("images")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public List<string>? Images { get; set; }

        [JsonPropertyName("options")]
        public Dictionary<string, object> Options { get; set; } = new()
        {
            ["temperature"] = 0.7,
            ["top_p"] = 0.9
        };
    }

    public class OllamaGenerateResponse
    {
        [JsonPropertyName("response")]
        public string Response { get; set; } = string.Empty;

        [JsonPropertyName("done")]
        public bool Done { get; set; } = false;
    }

    public class OllamaModelTag
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
    }

    public class OllamaTagsResponse
    {
        [JsonPropertyName("models")]
        public List<OllamaModelTag> Models { get; set; } = new();
    }
}
