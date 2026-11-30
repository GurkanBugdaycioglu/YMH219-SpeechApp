using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Speech.Recognition;

namespace YMH219_SpeechApp.Services;

public class SpeechToTextService : IDisposable
{
    private SpeechRecognitionEngine? _recognizer;

    public bool IsListening { get; private set; }

    public event Action<string>? SpeechRecognized;
    public event Action<string>? SpeechHypothesized;
    public event Action<string>? ErrorOccurred;
    public event Action<bool>? ListeningStateChanged;

    public static IReadOnlyList<RecognizerInfo> GetInstalledRecognizers()
    {
        try
        {
            return SpeechRecognitionEngine.InstalledRecognizers()
                .ToList()
                .AsReadOnly();
        }
        catch
        {
            return Array.Empty<RecognizerInfo>();
        }
    }

    public void StartListening(CultureInfo? culture = null)
    {
        if (IsListening) return;

        var recognizers = GetInstalledRecognizers();
        if (recognizers.Count == 0)
        {
            throw new InvalidOperationException(
                "Sistemde yüklü Windows Konuşma Tanıma (Speech Recognition) dil paketi bulunamadı.\n" +
                "Windows Ayarlar > Zaman ve Dil > Konuşma bölümünden bir konuşma dili yükleyin.");
        }

        try
        {
            CleanupRecognizer();

            CultureInfo targetCulture = culture ?? recognizers[0].Culture;
            _recognizer = new SpeechRecognitionEngine(targetCulture);
            _recognizer.LoadGrammar(new DictationGrammar());
            _recognizer.SetInputToDefaultAudioDevice();

            _recognizer.SpeechHypothesized += OnSpeechHypothesized;
            _recognizer.SpeechRecognized += OnSpeechRecognized;
            _recognizer.RecognizeCompleted += OnRecognizeCompleted;

            _recognizer.RecognizeAsync(RecognizeMode.Multiple);
            IsListening = true;
            ListeningStateChanged?.Invoke(true);
        }
        catch (InvalidOperationException ex)
        {
            CleanupRecognizer();
            throw new InvalidOperationException(
                $"Mikrofon aygıtı başlatılamadı. Sistemde aktif bir mikrofon takılı olduğundan emin olun.\nDetay: {ex.Message}", ex);
        }
        catch (Exception ex)
        {
            CleanupRecognizer();
            throw new InvalidOperationException($"Konuşma tanıma başlatılamadı: {ex.Message}", ex);
        }
    }

    public void StopListening()
    {
        if (!IsListening || _recognizer == null) return;

        try
        {
            _recognizer.RecognizeAsyncStop();
        }
        catch
        {
            _recognizer.RecognizeAsyncCancel();
        }
        finally
        {
            IsListening = false;
            ListeningStateChanged?.Invoke(false);
        }
    }

    private void OnSpeechHypothesized(object? sender, SpeechHypothesizedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(e.Result?.Text))
        {
            SpeechHypothesized?.Invoke(e.Result.Text);
        }
    }

    private void OnSpeechRecognized(object? sender, SpeechRecognizedEventArgs e)
    {
        if (!string.IsNullOrWhiteSpace(e.Result?.Text))
        {
            SpeechRecognized?.Invoke(e.Result.Text);
        }
    }

    private void OnRecognizeCompleted(object? sender, RecognizeCompletedEventArgs e)
    {
        IsListening = false;
        ListeningStateChanged?.Invoke(false);

        if (e.Error != null)
        {
            ErrorOccurred?.Invoke($"Dinleme sırasında ses hatası oluştu: {e.Error.Message}");
        }
    }

    private void CleanupRecognizer()
    {
        if (_recognizer == null) return;

        try
        {
            _recognizer.SpeechHypothesized -= OnSpeechHypothesized;
            _recognizer.SpeechRecognized -= OnSpeechRecognized;
            _recognizer.RecognizeCompleted -= OnRecognizeCompleted;
            _recognizer.RecognizeAsyncCancel();
            _recognizer.Dispose();
        }
        catch { }
        finally
        {
            _recognizer = null;
            IsListening = false;
        }
    }

    public void Dispose()
    {
        CleanupRecognizer();
    }
}