using System;
using System.Speech.Synthesis;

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
                throw new ArgumentException("Text cannot be null or empty.", nameof(text));

            synthesizer.SpeakAsync(text);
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