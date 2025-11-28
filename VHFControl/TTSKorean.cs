using System;
using System.Speech.Synthesis;
using System.Threading.Tasks;

namespace VHFControl
{
    public class TTSKorean
    {
        private SpeechSynthesizer synthesizer;

        public TTSKorean()
        {
            synthesizer = new SpeechSynthesizer();

            // Set the synthesizer to use a Korean voice if available
            foreach (var voice in synthesizer.GetInstalledVoices())
            {
                if (voice.VoiceInfo.Culture.Name.StartsWith("ko")) // Check for Korean culture
                {
                    synthesizer.SelectVoice(voice.VoiceInfo.Name);
                    break;
                }
            }
        }

        public void Speak(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return; // no-op for empty

            try
            {
                synthesizer.SpeakAsync(text);
            }
            catch
            {
                // ignore
            }
        }

        // Async speak that completes when TTS finishes speaking
        public Task SpeakAsync(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return Task.CompletedTask;

            var tcs = new TaskCompletionSource<object>();
            EventHandler<SpeakCompletedEventArgs> handler = null;
            handler = (s, e) =>
            {
                try
                {
                    synthesizer.SpeakCompleted -= handler;
                    if (e.Error != null) tcs.TrySetException(e.Error);
                    else if (e.Cancelled) tcs.TrySetCanceled();
                    else tcs.TrySetResult(null);
                }
                catch (Exception ex)
                {
                    tcs.TrySetException(ex);
                }
            };

            synthesizer.SpeakCompleted += handler;
            try
            {
                synthesizer.SpeakAsync(text);
            }
            catch (Exception ex)
            {
                synthesizer.SpeakCompleted -= handler;
                tcs.TrySetException(ex);
            }

            return tcs.Task;
        }

        public void Stop()
        {
            synthesizer.SpeakAsyncCancelAll();
        }

        public void Dispose()
        {
            synthesizer.Dispose();
        }
    }
}