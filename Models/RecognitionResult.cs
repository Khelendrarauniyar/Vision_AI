namespace ImageRecognitionApp.Models;

public class RecognitionResult
{
    public string Scene { get; set; } = string.Empty;
    public List<DetectedObject> Objects { get; set; } = new();
    public List<string> Colors { get; set; } = new();
    public string Mood { get; set; } = string.Empty;
    public string Details { get; set; } = string.Empty;
    public DateTime AnalyzedAt { get; set; }
    public string? ErrorMessage { get; set; }

    public bool HasError => !string.IsNullOrWhiteSpace(ErrorMessage);
}

public class DetectedObject
{
    public string Name { get; set; } = string.Empty;
    public string Confidence { get; set; } = "medium";

    public string ConfidenceBadgeClass => Confidence.ToLowerInvariant() switch
    {
        "high"   => "badge-high",
        "low"    => "badge-low",
        _        => "badge-medium"
    };
}
