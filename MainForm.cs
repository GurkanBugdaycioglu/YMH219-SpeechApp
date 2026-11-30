using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Speech.Recognition;
using System.Speech.Synthesis;
using System.Text;
using System.Windows.Forms;
using YMH219_SpeechApp.Models;
using YMH219_SpeechApp.Services;

namespace YMH219_SpeechApp;

public partial class MainForm : Form
{
    private readonly TextToSpeechService _ttsService = new();
    private readonly SpeechToTextService _sttService = new();
    private readonly List<SpeechOperationLog> _operationLogs = new();
    private readonly List<RecognizerInfo> _installedRecognizers = new();
    private ActiveSpeechMode _currentMode = ActiveSpeechMode.Idle;
    private Label _lblActiveStatus = null!;
    private ComboBox _cmbVoices = null!;
    private TrackBar _trkRate = null!;
    private Label _lblRateValue = null!;
    private TextBox _txtTtsInput = null!;
    private Button _btnSpeak = null!;
    private Button _btnPause = null!;
    private Button _btnStopTts = null!;
    private ComboBox _cmbRecognizers = null!;
    private Button _btnStartListen = null!;
    private Button _btnStopListen = null!;
    private Button _btnClearStt = null!;
    private Label _lblHypothesis = null!;
    private TextBox _txtSttOutput = null!;
    private ListBox _lstHistory = null!;
    private Button _btnExportTxt = null!;
    private Button _btnClearHistory = null!;

    public MainForm()
    {
        InitializeComponent();
        SetupForm();
        InitializeControls();
        LoadAudioDevicesAndVoices();
        BindServiceEvents();
        UpdateModeUI(ActiveSpeechMode.Idle);
    }

    private void SetupForm()
    {
        this.Text = "Speech-to-Text ve Text-to-Speech Uygulaması";
        this.ClientSize = new Size(860, 620);
        this.FormBorderStyle = FormBorderStyle.FixedSingle;
        this.MaximizeBox = false;
        this.StartPosition = FormStartPosition.CenterScreen;
    }

    private void InitializeControls()
    {
        _lblActiveStatus = new Label
        {
            Location = new Point(18, 12),
            Size = new Size(824, 30),
            Font = new Font("Segoe UI", 10f, FontStyle.Bold),
            TextAlign = ContentAlignment.MiddleLeft,
            BackColor = Color.FromArgb(240, 242, 245),
            Padding = new Padding(8, 0, 0, 0)
        };

        var grpTts = new GroupBox
        {
            Text = "Text-to-Speech",
            Location = new Point(18, 52),
            Size = new Size(404, 325),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };

        var lblVoice = new Label { Text = "Ses Paketi:", Location = new Point(14, 28), Size = new Size(80, 22), Font = new Font("Segoe UI", 9f) };
        _cmbVoices = new ComboBox
        {
            Location = new Point(98, 25),
            Size = new Size(290, 25),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9f)
        };
        _cmbVoices.SelectedIndexChanged += (s, e) =>
        {
            if (_cmbVoices.SelectedItem is string voice)
                _ttsService.SelectVoice(voice);
        };

        var lblRate = new Label { Text = "Okuma Hızı:", Location = new Point(14, 62), Size = new Size(80, 22), Font = new Font("Segoe UI", 9f) };
        _trkRate = new TrackBar
        {
            Location = new Point(94, 56),
            Size = new Size(245, 35),
            Minimum = -10,
            Maximum = 10,
            Value = 0,
            TickFrequency = 2,
            AutoSize = false
        };
        _lblRateValue = new Label { Text = "0", Location = new Point(346, 62), Size = new Size(40, 22), Font = new Font("Segoe UI", 9f, FontStyle.Bold) };
        _trkRate.ValueChanged += (s, e) =>
        {
            _lblRateValue.Text = _trkRate.Value.ToString();
            _ttsService.SetRate(_trkRate.Value);
        };

        _txtTtsInput = new TextBox
        {
            Location = new Point(14, 98),
            Size = new Size(374, 165),
            Multiline = true,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Segoe UI", 9.5f),
            Text = ""
        };

        _btnSpeak = new Button
        {
            Text = "Seslendir / Devam",
            Location = new Point(14, 275),
            Size = new Size(138, 34),
            BackColor = Color.FromArgb(46, 125, 50),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold)
        };
        _btnSpeak.Click += BtnSpeak_Click;

        _btnPause = new Button
        {
            Text = "Duraklat",
            Location = new Point(160, 275),
            Size = new Size(110, 34),
            BackColor = Color.FromArgb(237, 108, 2),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold)
        };
        _btnPause.Click += BtnPause_Click;

        _btnStopTts = new Button
        {
            Text = "Durdur",
            Location = new Point(278, 275),
            Size = new Size(110, 34),
            BackColor = Color.FromArgb(198, 40, 40),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold)
        };
        _btnStopTts.Click += BtnStopTts_Click;

        grpTts.Controls.AddRange(new Control[]
        {
            lblVoice, _cmbVoices, lblRate, _trkRate, _lblRateValue,
            _txtTtsInput, _btnSpeak, _btnPause, _btnStopTts
        });

        var grpStt = new GroupBox
        {
            Text = "Speech-to-Text",
            Location = new Point(438, 52),
            Size = new Size(404, 325),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };

        var lblLang = new Label { Text = "Tanıma Dili:", Location = new Point(14, 28), Size = new Size(80, 22), Font = new Font("Segoe UI", 9f) };
        _cmbRecognizers = new ComboBox
        {
            Location = new Point(98, 25),
            Size = new Size(290, 25),
            DropDownStyle = ComboBoxStyle.DropDownList,
            Font = new Font("Segoe UI", 9f)
        };

        _lblHypothesis = new Label
        {
            Text = "Anlık Algılama: -",
            Location = new Point(14, 62),
            Size = new Size(374, 22),
            Font = new Font("Segoe UI", 8.5f, FontStyle.Italic),
            ForeColor = Color.DimGray
        };

        _txtSttOutput = new TextBox
        {
            Location = new Point(14, 98),
            Size = new Size(374, 165),
            Multiline = true,
            ReadOnly = true,
            ScrollBars = ScrollBars.Vertical,
            BackColor = Color.White,
            Font = new Font("Segoe UI", 9.5f)
        };

        _btnStartListen = new Button
        {
            Text = "Dinlemeyi Başlat",
            Location = new Point(14, 275),
            Size = new Size(138, 34),
            BackColor = Color.FromArgb(25, 118, 210),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold)
        };
        _btnStartListen.Click += BtnStartListen_Click;

        _btnStopListen = new Button
        {
            Text = "Durdur",
            Location = new Point(160, 275),
            Size = new Size(110, 34),
            BackColor = Color.FromArgb(198, 40, 40),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f, FontStyle.Bold)
        };
        _btnStopListen.Click += BtnStopListen_Click;

        _btnClearStt = new Button
        {
            Text = "Metni Temizle",
            Location = new Point(278, 275),
            Size = new Size(110, 34),
            Font = new Font("Segoe UI", 9f)
        };
        _btnClearStt.Click += (s, e) =>
        {
            _txtSttOutput.Clear();
            _lblHypothesis.Text = "Anlık Algılama: -";
        };

        grpStt.Controls.AddRange(new Control[]
        {
            lblLang, _cmbRecognizers, _lblHypothesis, _txtSttOutput,
            _btnStartListen, _btnStopListen, _btnClearStt
        });

        var lblHistory = new Label
        {
            Text = "Zaman Damgalı TTS / STT İşlem Kayıtları",
            Location = new Point(18, 388),
            Size = new Size(520, 24),
            Font = new Font("Segoe UI", 9.5f, FontStyle.Bold)
        };

        _btnExportTxt = new Button
        {
            Text = "Kayıtları Dışa Aktar (.txt)",
            Location = new Point(560, 384),
            Size = new Size(175, 28),
            BackColor = Color.FromArgb(55, 71, 79),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Font = new Font("Segoe UI", 9f)
        };
        _btnExportTxt.Click += BtnExportTxt_Click;

        _btnClearHistory = new Button
        {
            Text = "Geçmişi Sil",
            Location = new Point(742, 384),
            Size = new Size(100, 28),
            Font = new Font("Segoe UI", 9f)
        };
        _btnClearHistory.Click += (s, e) =>
        {
            _operationLogs.Clear();
            _lstHistory.Items.Clear();
        };

        _lstHistory = new ListBox
        {
            Location = new Point(18, 418),
            Size = new Size(824, 185),
            Font = new Font("Consolas", 9f),
            HorizontalScrollbar = true
        };

        this.Controls.AddRange(new Control[]
        {
            _lblActiveStatus, grpTts, grpStt,
            lblHistory, _btnExportTxt, _btnClearHistory, _lstHistory
        });
    }

    private void LoadAudioDevicesAndVoices()
    {
        var voices = _ttsService.GetInstalledVoices();
        foreach (var voice in voices)
        {
            _cmbVoices.Items.Add(voice);
        }
        if (_cmbVoices.Items.Count > 0)
            _cmbVoices.SelectedIndex = 0;

        var recognizers = SpeechToTextService.GetInstalledRecognizers();
        _installedRecognizers.AddRange(recognizers);
        foreach (var rec in _installedRecognizers)
        {
            _cmbRecognizers.Items.Add($"{rec.Culture.DisplayName} ({rec.Culture.Name})");
        }
        if (_cmbRecognizers.Items.Count > 0)
            _cmbRecognizers.SelectedIndex = 0;
        else
            _cmbRecognizers.Items.Add("Yüklü konuşma tanıma dili bulunamadı");
    }

    private void BindServiceEvents()
    {
        _ttsService.StateChanged += state =>
        {
            RunOnUiThread(() =>
            {
                ActiveSpeechMode mode = state switch
                {
                    SynthesizerState.Speaking => ActiveSpeechMode.Speaking,
                    SynthesizerState.Paused => ActiveSpeechMode.Paused,
                    _ => _sttService.IsListening ? ActiveSpeechMode.Listening : ActiveSpeechMode.Idle
                };
                UpdateModeUI(mode);
            });
        };

        _sttService.SpeechHypothesized += partialText =>
        {
            RunOnUiThread(() => _lblHypothesis.Text = $"Anlık Algılama: {partialText}...");
        };

        _sttService.SpeechRecognized += recognizedText =>
        {
            RunOnUiThread(() =>
            {
                _lblHypothesis.Text = "Anlık Algılama: -";
                if (!string.IsNullOrEmpty(_txtSttOutput.Text))
                    _txtSttOutput.AppendText(Environment.NewLine);

                _txtSttOutput.AppendText(recognizedText);
                AddOperationLog("STT", recognizedText);
            });
        };

        _sttService.ListeningStateChanged += isListening =>
        {
            RunOnUiThread(() =>
            {
                UpdateModeUI(isListening ? ActiveSpeechMode.Listening : ActiveSpeechMode.Idle);
            });
        };

        _sttService.ErrorOccurred += errorMessage =>
        {
            RunOnUiThread(() =>
            {
                UpdateModeUI(ActiveSpeechMode.Idle);
                MessageBox.Show(errorMessage, "Ses Tanıma Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            });
        };
    }

    private void BtnSpeak_Click(object? sender, EventArgs e)
    {
        string text = _txtTtsInput.Text.Trim();
        if (string.IsNullOrEmpty(text))
        {
            MessageBox.Show("Lütfen seslendirilecek bir metin girin.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        try
        {
            bool wasPaused = _ttsService.State == SynthesizerState.Paused;
            _ttsService.Speak(text);
            if (!wasPaused)
            {
                AddOperationLog("TTS", text);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Seslendirme başlatılamadı:\n{ex.Message}", "TTS Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void BtnPause_Click(object? sender, EventArgs e)
    {
        _ttsService.Pause();
    }

    private void BtnStopTts_Click(object? sender, EventArgs e)
    {
        _ttsService.Stop();
    }

    private void BtnStartListen_Click(object? sender, EventArgs e)
    {
        try
        {
            CultureInfo? selectedCulture = null;
            if (_cmbRecognizers.SelectedIndex >= 0 && _cmbRecognizers.SelectedIndex < _installedRecognizers.Count)
            {
                selectedCulture = _installedRecognizers[_cmbRecognizers.SelectedIndex].Culture;
            }

            _sttService.StartListening(selectedCulture);
        }
        catch (Exception ex)
        {
            UpdateModeUI(ActiveSpeechMode.Idle);
            MessageBox.Show(ex.Message, "Mikrofon / Tanıma Hatası", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void BtnStopListen_Click(object? sender, EventArgs e)
    {
        _sttService.StopListening();
        _lblHypothesis.Text = "Anlık Algılama: -";
    }

    private void BtnExportTxt_Click(object? sender, EventArgs e)
    {
        if (_operationLogs.Count == 0)
        {
            MessageBox.Show("Dışa aktarılacak işlem kaydı bulunmuyor.", "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var dialog = new SaveFileDialog
        {
            Filter = "Metin Dosyası (*.txt)|*.txt",
            Title = "TTS / STT İşlem Kayıtlarını Kaydet",
            FileName = $"speech_logs_{DateTime.Now:yyyyMMdd_HHmmss}.txt"
        };

        if (dialog.ShowDialog() != DialogResult.OK) return;

        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("SPEECH-TO-TEXT & TEXT-TO-SPEECH İŞLEM KAYITLARI");
            sb.AppendLine($"Oluşturulma Tarihi : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"Toplam İşlem       : {_operationLogs.Count}");
            sb.AppendLine(new string('-', 60));

            foreach (var log in _operationLogs)
            {
                sb.AppendLine(log.ToString());
            }

            File.WriteAllText(dialog.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show("Kayıtlar başarıyla dışa aktarıldı.", "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Dosya kaydedilemedi:\n{ex.Message}", "Kayıt Hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void AddOperationLog(string operationType, string text)
    {
        var entry = new SpeechOperationLog(operationType, text);
        _operationLogs.Add(entry);
        _lstHistory.Items.Add(entry.ToString());
        _lstHistory.TopIndex = _lstHistory.Items.Count - 1;
    }

    private void UpdateModeUI(ActiveSpeechMode mode)
    {
        _currentMode = mode;

        switch (mode)
        {
            case ActiveSpeechMode.Speaking:
                _lblActiveStatus.Text = "DURUM: METİN SESLENDİRİLİYOR";
                _lblActiveStatus.ForeColor = Color.FromArgb(46, 125, 50);
                _btnSpeak.Enabled = false;
                _btnPause.Enabled = true;
                _btnStopTts.Enabled = true;
                _btnStartListen.Enabled = false;
                _btnStopListen.Enabled = false;
                break;

            case ActiveSpeechMode.Paused:
                _lblActiveStatus.Text = "DURUM: SESLENDİRME DURAKLATILDI";
                _lblActiveStatus.ForeColor = Color.FromArgb(237, 108, 2);
                _btnSpeak.Enabled = true;
                _btnPause.Enabled = false;
                _btnStopTts.Enabled = true;
                _btnStartListen.Enabled = false;
                _btnStopListen.Enabled = false;
                break;

            case ActiveSpeechMode.Listening:
                _lblActiveStatus.Text = "DURUM: MİKROFON DİNLENİYOR";
                _lblActiveStatus.ForeColor = Color.FromArgb(25, 118, 210);
                _btnSpeak.Enabled = false;
                _btnPause.Enabled = false;
                _btnStopTts.Enabled = false;
                _btnStartListen.Enabled = false;
                _btnStopListen.Enabled = true;
                break;

            default:
                _lblActiveStatus.Text = "DURUM: BEKLEMEDE";
                _lblActiveStatus.ForeColor = Color.FromArgb(60, 60, 60);
                _btnSpeak.Enabled = true;
                _btnPause.Enabled = false;
                _btnStopTts.Enabled = false;
                _btnStartListen.Enabled = true;
                _btnStopListen.Enabled = false;
                break;
        }
    }

    private void RunOnUiThread(Action action)
    {
        if (IsDisposed) return;
        if (InvokeRequired)
        {
            BeginInvoke(action);
            return;
        }
        action();
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _ttsService.Dispose();
        _sttService.Dispose();
        base.OnFormClosing(e);
    }
}