namespace ModerationAI.Services.Moderation;

public interface IModerationService
{
    public bool IsClean(string text, float threshold = 0.7f);
}