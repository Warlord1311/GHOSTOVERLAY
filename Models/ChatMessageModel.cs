using System;

namespace GhostOverlay.Windows.Models
{
    public class ChatMessageModel
    {
        public string Role { get; set; } = "user"; // "user" or "gemini" / "assistant"
        public string Text { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.Now;

        public bool IsUser => Role.Equals("user", StringComparison.OrdinalIgnoreCase);
        public bool IsAssistant => !IsUser;
    }
}
