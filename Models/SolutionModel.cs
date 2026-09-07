using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace GhostOverlay.Windows.Models
{
    public class SolutionData
    {
        [JsonPropertyName("code")]
        public string Code { get; set; } = string.Empty;

        [JsonPropertyName("problem_statement")]
        public string ProblemStatement { get; set; } = string.Empty;

        [JsonPropertyName("context")]
        public string Context { get; set; } = string.Empty;

        [JsonPropertyName("suggested_responses")]
        public List<string> SuggestedResponses { get; set; } = new();

        [JsonPropertyName("reasoning")]
        public string Reasoning { get; set; } = string.Empty;

        [JsonPropertyName("initial_thoughts")]
        public List<string> InitialThoughts { get; set; } = new();

        [JsonPropertyName("thought_steps")]
        public List<string> ThoughtSteps { get; set; } = new();
    }

    public class SolutionContainer
    {
        [JsonPropertyName("solution")]
        public SolutionData Solution { get; set; } = new();
    }

    public class ProblemStatementData
    {
        [JsonPropertyName("problem_statement")]
        public string ProblemStatement { get; set; } = string.Empty;

        [JsonPropertyName("input_format")]
        public Dictionary<string, object> InputFormat { get; set; } = new();

        [JsonPropertyName("output_format")]
        public Dictionary<string, object> OutputFormat { get; set; } = new();

        [JsonPropertyName("complexity")]
        public ComplexityData Complexity { get; set; } = new();

        [JsonPropertyName("test_cases")]
        public List<Dictionary<string, object>> TestCases { get; set; } = new();

        [JsonPropertyName("constraints")]
        public List<Dictionary<string, object>> Constraints { get; set; } = new();

        [JsonPropertyName("difficulty")]
        public string Difficulty { get; set; } = "custom";
    }

    public class ComplexityData
    {
        [JsonPropertyName("time")]
        public string Time { get; set; } = "N/A";

        [JsonPropertyName("space")]
        public string Space { get; set; } = "N/A";
    }

    public class DebugSolutionResult
    {
        [JsonPropertyName("old_code")]
        public string OldCode { get; set; } = string.Empty;

        [JsonPropertyName("new_code")]
        public string NewCode { get; set; } = string.Empty;

        [JsonPropertyName("thoughts")]
        public List<string> Thoughts { get; set; } = new();

        [JsonPropertyName("time_complexity")]
        public string TimeComplexity { get; set; } = "O(1)";

        [JsonPropertyName("space_complexity")]
        public string SpaceComplexity { get; set; } = "O(1)";
    }

    public class AnalysisResult
    {
        [JsonPropertyName("text")]
        public string Text { get; set; } = string.Empty;

        [JsonPropertyName("timestamp")]
        public long Timestamp { get; set; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }
}
