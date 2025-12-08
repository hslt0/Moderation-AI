using Tesseract;

namespace ModerationAI.Services.TextRecognition;

public record OcrResult(string Text, float Confidence);

public class TesseractOcrService : IOcrService, IDisposable
{
    private readonly TesseractEngine _engine;

    public TesseractOcrService()
    {
        var baseDir = AppContext.BaseDirectory;
        var dataPath = Path.Combine(baseDir, "Resources", "AI", "TextRecognition");
        
        try 
        {
            _engine = new TesseractEngine(dataPath, "eng", EngineMode.Default);
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"Не вдалося ініціалізувати Tesseract. Перевір чи існує папка {dataPath} і чи є там файл eng.traineddata. Помилка: {ex.Message}");
        }
    }

    public OcrResult Predict(Stream imageStream)
    {
        using var memoryStream = new MemoryStream();
        imageStream.CopyTo(memoryStream);
        return Predict(memoryStream.ToArray());
    }

    public OcrResult Predict(byte[] imageBytes)
    {
        try 
        {
            using var img = Pix.LoadFromMemory(imageBytes);
            
            using var page = _engine.Process(img);
            
            var text = page.GetText();
            
            var meanConfidence = page.GetMeanConfidence();

            return string.IsNullOrWhiteSpace(text)
                ? new OcrResult(string.Empty, 0)
                : new OcrResult(text.Trim(), meanConfidence );
        }
        catch
        {
            return new OcrResult(string.Empty, 0);
        }
    }

    public void Dispose()
    {
        _engine.Dispose();
        GC.SuppressFinalize(this);
    }
}