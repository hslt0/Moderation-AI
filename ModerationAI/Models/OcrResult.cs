namespace ModerationAI.Models;

/// <summary>
/// Represents the output of the OCR process for a specific image region.
/// </summary>
/// <param name="Text">The recognized text string.</param>
/// <param name="Confidence">A list of confidence scores corresponding to each recognized character.</param>
public record OcrResult(string Text, List<float> Confidence);
