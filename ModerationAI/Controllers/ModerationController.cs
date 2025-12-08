using Microsoft.AspNetCore.Mvc;
using ModerationAI.Models;
using ModerationAI.Services.Moderation;
using ModerationAI.Services.TextRecognition;

namespace ModerationAI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ModerationController(
    IModerationService moderationService, 
    IOcrService ocrService) : ControllerBase
{
    [HttpPost("check")]
    public IActionResult Check([FromBody] TextRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Text)) return BadRequest();

        var isSafe = moderationService.IsClean(request.Text);
            
        return Ok(new {
            isSafe, 
            message = isSafe ? "Approved" : "Blocked" 
        });
    }

    [HttpPost("check-image")]
    [Consumes("multipart/form-data")]
    public IActionResult CheckImage(IFormFile? file)
    {
        if (file is null || file.Length == 0) return BadRequest("File is empty");

        using var stream = file.OpenReadStream();
        
        var ocrResult = ocrService.Predict(stream);

        if (ocrResult.Confidence <= 0.3) return BadRequest("Confidence is low");

        var isSafe = moderationService.IsClean(ocrResult.Text);

        return Ok(new
        {
            isSafe,
            message = isSafe ? "Approved" : "Blocked"
        });
    }
}