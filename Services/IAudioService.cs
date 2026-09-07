using System;
using System.Threading.Tasks;

namespace GhostOverlay.Windows.Services
{
    public interface IAudioService
    {
        bool IsRecording { get; }
        event Action<string>? SpeechRecognized;
        event Action<string>? ErrorOccurred;

        void StartRecording();
        void StopRecording();
        Task<string> GetRecordedAudioBase64Async();
    }
}
