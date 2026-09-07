using System;
using System.IO;
using System.Threading.Tasks;
using NAudio.Wave;

namespace GhostOverlay.Windows.Services
{
    public class AudioService : IAudioService, IDisposable
    {
        private WaveInEvent? _waveIn;
        private MemoryStream? _audioStream;
        private WaveFileWriter? _writer;

        public bool IsRecording { get; private set; }
        public event Action<string>? SpeechRecognized;
        public event Action<string>? ErrorOccurred;

        public void StartRecording()
        {
            if (IsRecording) return;

            try
            {
                _audioStream = new MemoryStream();
                _waveIn = new WaveInEvent
                {
                    WaveFormat = new WaveFormat(16000, 1) // 16kHz mono optimal for LLM/ASR
                };

                _writer = new WaveFileWriter(_audioStream, _waveIn.WaveFormat);

                _waveIn.DataAvailable += (s, a) =>
                {
                    _writer?.Write(a.Buffer, 0, a.BytesRecorded);
                };

                _waveIn.RecordingStopped += (s, a) =>
                {
                    _writer?.Flush();
                };

                _waveIn.StartRecording();
                IsRecording = true;
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke($"Failed to access microphone: {ex.Message}");
                IsRecording = false;
            }
        }

        public void StopRecording()
        {
            if (!IsRecording) return;

            try
            {
                _waveIn?.StopRecording();
                _waveIn?.Dispose();
                _waveIn = null;
                _writer?.Flush();
                _writer?.Dispose();
                _writer = null;
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(ex.Message);
            }
            finally
            {
                IsRecording = false;
            }
        }

        public Task<string> GetRecordedAudioBase64Async()
        {
            if (_audioStream == null) return Task.FromResult(string.Empty);

            try
            {
                byte[] bytes = _audioStream.ToArray();
                return Task.FromResult(Convert.ToBase64String(bytes));
            }
            catch
            {
                return Task.FromResult(string.Empty);
            }
        }

        public void Dispose()
        {
            StopRecording();
            _audioStream?.Dispose();
        }
    }
}
