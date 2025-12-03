using Microsoft.AspNetCore.Mvc;
using ModerationAI.Models;
using ModerationAI.Services.Moderation;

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
}