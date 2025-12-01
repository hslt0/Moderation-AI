namespace ModerationAI.Services
{
    public interface IModerationService
    {
        Dictionary<string, float> AnalyzeText(string text);

        bool IsClean(string text, float threshold = 0.7f);
    }
}