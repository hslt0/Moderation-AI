using ModerationAI.Models;

namespace ModerationAI.Services.TextRecognition;

public interface IOcrService
{
    public OcrResult Predict(byte[] imageBytes);

    public OcrResult Predict(Stream imageStream);
}