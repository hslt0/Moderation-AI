using Microsoft.AspNetCore.Mvc;
using ModerationAI.Models.Dto;
using ModerationAI.Services;

namespace ModerationAI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ModerationController(IModerationService moderationService) : ControllerBase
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

    [HttpPost("debug")]
    public IActionResult Debug([FromBody] TextRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Text)) return BadRequest();

        var scores = moderationService.AnalyzeText(request.Text);
        return Ok(scores);
    }
}