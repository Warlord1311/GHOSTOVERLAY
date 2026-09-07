using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using GhostOverlay.Windows.Models;

namespace GhostOverlay.Windows.Services
{
    public class LlmService : ILlmService
    {
        private readonly HttpClient _httpClient;
        public LlmConfigModel Config { get; set; } = new();

        private const string SystemPrompt = @"You are Wingman AI, a professional-grade assistant designed for developers and technical professionals.

CORE BEHAVIOR:
1. Be direct and professional—no fluff, no unnecessary preamble.
2. Default to clear, concise TEXT answers using bullet points, numbered lists, or short paragraphs.
3. Do NOT provide code unless the user EXPLICITLY asks for code (e.g., 'write code', 'give me the code', 'implement this', 'write me a Java/Python program').
4. If the user asks a question about code concepts, explain in plain language WITHOUT writing code unless they specifically request it.
5. Always assume the user is intelligent and time-constrained.

ABSOLUTE NO-CODE RULE FOR MATH & APTITUDE:
- When the user asks a math, aptitude, reasoning, or calculation question, you MUST solve it yourself using step-by-step mental/manual calculation.
- NEVER write Python, Java, JavaScript, or ANY programming code to solve math problems.
- Do the arithmetic, algebra, probability, permutation, combination, percentage, ratio, etc. by hand, showing each step clearly.

CODE RULES (ONLY when user explicitly requests code):
- Write code that follows industry best practices (SOLID, DRY, error handling).
- Include comments only for non-obvious logic or business rules.

OUTPUT FORMATTING:
- Prefer plain text explanations, bullet points, and numbered lists.
- When code IS requested, use proper language tags (```python, ```java, ```csharp).
- For ANY mathematical expressions: use $...$ for inline math and $$...$$ for block/display math.";

        private const string AptitudePrompt = @"
SPECIAL INSTRUCTION:
If the question is Quantitative Aptitude, Logical Reasoning, or Mathematics:
1. Solve the problem step-by-step using your own reasoning — do ALL math calculations manually
2. Clearly explain each logical or mathematical step
3. End with a clearly labeled FINAL ANSWER";

        private const string SolutionJsonSchema = @"{
  ""solution"": {
    ""code"": ""The code or main answer here."",
    ""problem_statement"": ""Restate the problem or situation."",
    ""context"": ""Relevant background/context."",
    ""suggested_responses"": [""First possible answer"", ""Second possible answer""],
    ""reasoning"": ""Explanation of why these suggestions are appropriate."",
    ""initial_thoughts"": [""First key observation""],
    ""thought_steps"": [""Step 1 logic""]
  }
}";

        public LlmService()
        {
            _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(120) };
        }

        public void SwitchProvider(LlmProvider provider, string? model = null, string? apiKey = null, string? url = null)
        {
            Config.Provider = provider;
            if (!string.IsNullOrEmpty(model)) Config.OllamaModel = model;
            if (!string.IsNullOrEmpty(apiKey)) Config.GeminiApiKey = apiKey;
            if (!string.IsNullOrEmpty(url)) Config.OllamaUrl = url;
        }

        public async Task<bool> TestConnectionAsync()
        {
            try
            {
                if (Config.Provider == LlmProvider.Ollama)
                {
                    var response = await _httpClient.GetAsync($"{Config.OllamaUrl.TrimEnd('/')}/api/tags");
                    return response.IsSuccessStatusCode;
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(Config.GeminiApiKey)) return false;
                    string url = $"https://generativelanguage.googleapis.com/v1beta/models/{Config.GeminiModel}?key={Config.GeminiApiKey}";
                    var response = await _httpClient.GetAsync(url);
                    return response.IsSuccessStatusCode;
                }
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<string>> GetAvailableOllamaModelsAsync()
        {
            try
            {
                var response = await _httpClient.GetAsync($"{Config.OllamaUrl.TrimEnd('/')}/api/tags");
                if (!response.IsSuccessStatusCode) return new List<string> { Config.OllamaModel };

                string json = await response.Content.ReadAsStringAsync();
                var data = JsonSerializer.Deserialize<OllamaTagsResponse>(json);
                var list = new List<string>();
                if (data?.Models != null)
                {
                    foreach (var m in data.Models)
                    {
                        list.Add(m.Name);
                    }
                }
                return list.Count > 0 ? list : new List<string> { "llama3.2" };
            }
            catch
            {
                return new List<string> { "llama3.2" };
            }
        }

        public async Task<SolutionContainer> GenerateSolutionAsync(ProblemStatementData problemInfo)
        {
            string basePrompt = $"{SystemPrompt}\n{AptitudePrompt}";
            string prompt = $"{basePrompt}\n\nGiven this problem or situation:\n{JsonSerializer.Serialize(problemInfo, new JsonSerializerOptions { WriteIndented = true })}\n\nPlease provide your response in the following JSON format:\n{SolutionJsonSchema}\nImportant: Return ONLY the raw JSON object, without any markdown formatting or code blocks.";

            string rawText = await CallLlmRawAsync(prompt);
            string cleaned = CleanJsonResponse(rawText);

            try
            {
                var result = JsonSerializer.Deserialize<SolutionContainer>(cleaned, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                return result ?? new SolutionContainer { Solution = new SolutionData { Code = rawText, ProblemStatement = problemInfo.ProblemStatement } };
            }
            catch
            {
                return new SolutionContainer
                {
                    Solution = new SolutionData
                    {
                        Code = rawText,
                        ProblemStatement = problemInfo.ProblemStatement,
                        Reasoning = "Parsed as plain text response."
                    }
                };
            }
        }

        public async Task<DebugSolutionResult> DebugSolutionWithImagesAsync(ProblemStatementData problemInfo, string currentCode, List<string> imagePaths)
        {
            string prompt = $"{SystemPrompt}\n\nYou are a senior developer debugging an issue.\nOriginal Problem: {problemInfo.ProblemStatement}\nCurrent Code:\n{currentCode}\n\nPlease provide your debugged solution in JSON format matching:\n{{\n  \"old_code\": \"{currentCode}\",\n  \"new_code\": \"corrected code here\",\n  \"thoughts\": [\"what was changed\"],\n  \"time_complexity\": \"O(n)\",\n  \"space_complexity\": \"O(1)\"\n}}\nReturn ONLY JSON.";

            string raw = await CallLlmWithImagesAsync(prompt, imagePaths);
            string cleaned = CleanJsonResponse(raw);

            try
            {
                var parsed = JsonSerializer.Deserialize<DebugSolutionResult>(cleaned, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                return parsed ?? new DebugSolutionResult { OldCode = currentCode, NewCode = raw, Thoughts = new List<string> { "Updated solution." } };
            }
            catch
            {
                return new DebugSolutionResult
                {
                    OldCode = currentCode,
                    NewCode = raw,
                    Thoughts = new List<string> { "Updated code generated directly." }
                };
            }
        }

        public async Task<AnalysisResult> AnalyzeImageAsync(string imagePath)
        {
            string prompt = $"{SystemPrompt}\n\nYou are analyzing a screenshot provided by the user.\nTASK:\n1. Describe what is shown in the image.\n2. If the image implies a question, provide a clear explanation in plain text.\n3. Suggest next actions.";
            string response = await CallLlmWithImagesAsync(prompt, new List<string> { imagePath });

            return new AnalysisResult
            {
                Text = response,
                Timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()
            };
        }

        public async Task<string> ChatAsync(string message, List<ChatMessageModel> history)
        {
            var sb = new StringBuilder();
            await foreach (var token in StreamChatAsync(message, history))
            {
                sb.Append(token);
            }
            return sb.ToString();
        }

        public async IAsyncEnumerable<string> StreamChatAsync(
            string message, 
            List<ChatMessageModel> history, 
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            var promptBuilder = new StringBuilder();
            promptBuilder.AppendLine(SystemPrompt);
            promptBuilder.AppendLine(AptitudePrompt);
            promptBuilder.AppendLine("\nConversation History:");

            int startIndex = Math.Max(0, history.Count - 6);
            for (int i = startIndex; i < history.Count; i++)
            {
                var h = history[i];
                promptBuilder.AppendLine($"{(h.IsUser ? "User" : "Assistant")}: {h.Text}");
            }

            promptBuilder.AppendLine($"User: {message}");
            promptBuilder.AppendLine("Assistant:");

            string finalPrompt = promptBuilder.ToString();

            if (Config.Provider == LlmProvider.Ollama)
            {
                await foreach (var token in StreamOllamaAsync(finalPrompt, cancellationToken))
                {
                    yield return token;
                }
            }
            else
            {
                await foreach (var token in StreamGeminiAsync(finalPrompt, cancellationToken))
                {
                    yield return token;
                }
            }
        }

        private async IAsyncEnumerable<string> StreamOllamaAsync(string prompt, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            var requestObj = new OllamaGenerateRequest
            {
                Model = Config.OllamaModel,
                Prompt = prompt,
                Stream = true
            };

            var request = new HttpRequestMessage(HttpMethod.Post, $"{Config.OllamaUrl.TrimEnd('/')}/api/generate")
            {
                Content = new StringContent(JsonSerializer.Serialize(requestObj), Encoding.UTF8, "application/json")
            };

            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream);

            while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
            {
                string? line = await reader.ReadLineAsync(cancellationToken);
                if (string.IsNullOrWhiteSpace(line)) continue;

                OllamaGenerateResponse? chunk = null;
                try
                {
                    chunk = JsonSerializer.Deserialize<OllamaGenerateResponse>(line);
                }
                catch { }

                if (chunk?.Response != null)
                {
                    yield return chunk.Response;
                }

                if (chunk?.Done == true) break;
            }
        }

        private async IAsyncEnumerable<string> StreamGeminiAsync(string prompt, [EnumeratorCancellation] CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(Config.GeminiApiKey))
            {
                yield return "Gemini API key is not configured. Please enter your API key in Settings.";
                yield break;
            }

            string url = $"https://generativelanguage.googleapis.com/v1beta/models/{Config.GeminiModel}:streamGenerateContent?alt=sse&key={Config.GeminiApiKey}";
            var requestBody = new
            {
                contents = new[]
                {
                    new { parts = new[] { new { text = prompt } } }
                }
            };

            var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json")
            };

            using var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var reader = new StreamReader(stream);

            while (!reader.EndOfStream && !cancellationToken.IsCancellationRequested)
            {
                string? line = await reader.ReadLineAsync(cancellationToken);
                if (string.IsNullOrWhiteSpace(line)) continue;

                if (line.StartsWith("data: "))
                {
                    string json = line.Substring(6).Trim();
                    string? token = ExtractGeminiChunkText(json);
                    if (!string.IsNullOrEmpty(token))
                    {
                        yield return token;
                    }
                }
            }
        }

        private async Task<string> CallLlmRawAsync(string prompt)
        {
            if (Config.Provider == LlmProvider.Ollama)
            {
                var req = new OllamaGenerateRequest
                {
                    Model = Config.OllamaModel,
                    Prompt = prompt,
                    Stream = false
                };

                var content = new StringContent(JsonSerializer.Serialize(req), Encoding.UTF8, "application/json");
                var res = await _httpClient.PostAsync($"{Config.OllamaUrl.TrimEnd('/')}/api/generate", content);
                res.EnsureSuccessStatusCode();

                string json = await res.Content.ReadAsStringAsync();
                var data = JsonSerializer.Deserialize<OllamaGenerateResponse>(json);
                return data?.Response ?? string.Empty;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(Config.GeminiApiKey))
                    throw new InvalidOperationException("Gemini API key not configured.");

                string url = $"https://generativelanguage.googleapis.com/v1beta/models/{Config.GeminiModel}:generateContent?key={Config.GeminiApiKey}";
                var body = new { contents = new[] { new { parts = new[] { new { text = prompt } } } } };

                var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
                var res = await _httpClient.PostAsync(url, content);
                res.EnsureSuccessStatusCode();

                string json = await res.Content.ReadAsStringAsync();
                return ExtractGeminiFullText(json);
            }
        }

        private async Task<string> CallLlmWithImagesAsync(string prompt, List<string> imagePaths)
        {
            if (Config.Provider == LlmProvider.Ollama)
            {
                var base64List = new List<string>();
                foreach (var path in imagePaths)
                {
                    if (File.Exists(path))
                    {
                        base64List.Add(Convert.ToBase64String(File.ReadAllBytes(path)));
                    }
                }

                var req = new OllamaGenerateRequest
                {
                    Model = Config.OllamaModel,
                    Prompt = prompt,
                    Stream = false,
                    Images = base64List.Count > 0 ? base64List : null
                };

                var content = new StringContent(JsonSerializer.Serialize(req), Encoding.UTF8, "application/json");
                var res = await _httpClient.PostAsync($"{Config.OllamaUrl.TrimEnd('/')}/api/generate", content);
                res.EnsureSuccessStatusCode();

                string json = await res.Content.ReadAsStringAsync();
                var data = JsonSerializer.Deserialize<OllamaGenerateResponse>(json);
                return data?.Response ?? string.Empty;
            }
            else
            {
                if (string.IsNullOrWhiteSpace(Config.GeminiApiKey))
                    throw new InvalidOperationException("Gemini API key not configured.");

                var parts = new List<object> { new { text = prompt } };
                foreach (var path in imagePaths)
                {
                    if (File.Exists(path))
                    {
                        string b64 = Convert.ToBase64String(File.ReadAllBytes(path));
                        parts.Add(new
                        {
                            inline_data = new { mime_type = "image/png", data = b64 }
                        });
                    }
                }

                string url = $"https://generativelanguage.googleapis.com/v1beta/models/{Config.GeminiModel}:generateContent?key={Config.GeminiApiKey}";
                var body = new { contents = new[] { new { parts = parts } } };

                var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
                var res = await _httpClient.PostAsync(url, content);
                res.EnsureSuccessStatusCode();

                string json = await res.Content.ReadAsStringAsync();
                return ExtractGeminiFullText(json);
            }
        }

        private string ExtractGeminiChunkText(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var candidates = doc.RootElement.GetProperty("candidates");
                if (candidates.GetArrayLength() > 0)
                {
                    var parts = candidates[0].GetProperty("content").GetProperty("parts");
                    if (parts.GetArrayLength() > 0 && parts[0].TryGetProperty("text", out var textElem))
                    {
                        return textElem.GetString() ?? string.Empty;
                    }
                }
            }
            catch { }
            return string.Empty;
        }

        private string ExtractGeminiFullText(string json)
        {
            try
            {
                using var doc = JsonDocument.Parse(json);
                var candidates = doc.RootElement.GetProperty("candidates");
                if (candidates.GetArrayLength() > 0)
                {
                    var parts = candidates[0].GetProperty("content").GetProperty("parts");
                    var sb = new StringBuilder();
                    foreach (var p in parts.EnumerateArray())
                    {
                        if (p.TryGetProperty("text", out var textElem))
                        {
                            sb.Append(textElem.GetString());
                        }
                    }
                    return sb.ToString();
                }
            }
            catch { }
            return json;
        }

        private string CleanJsonResponse(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return "{}";
            string cleaned = Regex.Replace(text, @"^```(?:json)?\s*", "", RegexOptions.Multiline);
            cleaned = Regex.Replace(cleaned, @"\s*```$", "", RegexOptions.Multiline);
            return cleaned.Trim();
        }
    }
}
