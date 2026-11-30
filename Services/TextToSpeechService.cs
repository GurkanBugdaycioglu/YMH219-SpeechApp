using System;
using System.Collections.Generic;
using System.Linq;
using System.Speech.Synthesis;

namespace YMH219_SpeechApp.Services;

public class TextToSpeechService : IDisposable
{
    private readonly SpeechSynthesizer _synthesizer = new();

    public SynthesizerState State => _synthesizer.State;

    public event Action<SynthesizerState>? StateChanged;
    public event Action<string>? SpeakCompleted;

    public TextToSpeechService()
    {
        _synthesizer.SetOutputToDefaultAudioDevice();
        _synthesizer.StateChanged += (s, e) => StateChanged?.Invoke(e.State);
        _synthesizer.SpeakCompleted += (s, e) =>
        {
            if (!e.Cancelled && e.Error == null)
            {
                SpeakCompleted?.Invoke("Seslendirme tamamlandı.");
            }
        };
    }

    public IReadOnlyList<string> GetInstalledVoices()
    {
        return _synthesizer.GetInstalledVoices()
            .Where(v => v.Enabled)
            .Select(v => v.VoiceInfo.Name)
            .ToList()
            .AsReadOnly();
    }

    public void SelectVoice(string voiceName)
    {
        if (!string.IsNullOrWhiteSpace(voiceName))
        {
            _synthesizer.SelectVoice(voiceName);
        }
    }

    public void SetRate(int rate)
    {
        _synthesizer.Rate = Math.Clamp(rate, -10, 10);
    }

    public void Speak(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException("Seslendirilecek metin boş olamaz.");

        if (_synthesizer.State == SynthesizerState.Paused)
        {
            _synthesizer.Resume();
            return;
        }

        _synthesizer.SpeakAsyncCancelAll();
        _synthesizer.SpeakAsync(text.Trim());
    }

    public void Pause()
    {
        if (_synthesizer.State == SynthesizerState.Speaking)
        {
            _synthesizer.Pause();
        }
    }

    public void Resume()
    {
        if (_synthesizer.State == SynthesizerState.Paused)
        {
            _synthesizer.Resume();
        }
    }

    public void Stop()
    {
        _synthesizer.SpeakAsyncCancelAll();
    }

    public void Dispose()
    {
        _synthesizer.SpeakAsyncCancelAll();
        _synthesizer.Dispose();
    }
}