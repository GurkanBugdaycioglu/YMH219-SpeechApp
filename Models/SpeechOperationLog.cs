using System;

namespace YMH219_SpeechApp.Models;

public class SpeechOperationLog
{
    public DateTime Timestamp { get; }
    public string OperationType { get; }
    public string Text { get; }

    public SpeechOperationLog(string operationType, string text)
    {
        Timestamp = DateTime.Now;
        OperationType = operationType;
        Text = text.Trim();
    }

    public override string ToString()
    {
        return $"[{Timestamp:yyyy-MM-dd HH:mm:ss}] [{OperationType}] {Text}";
    }
}