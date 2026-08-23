using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WhatsAppAIBusiness.Api.Data;
using WhatsAppAIBusiness.Api.Helpers;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/debug")]
[Authorize(Roles = "Tenant")]
public class TenantKnowledgeDebugController : ControllerBase
{
    private readonly AppDbContext _dbContext;
    private readonly CurrentUserHelper _currentUser;

    public TenantKnowledgeDebugController(AppDbContext dbContext, CurrentUserHelper currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    [HttpGet("tenant-knowledge")]
    public async Task<IActionResult> GetTenantKnowledge()
    {
        var tenantId = _currentUser.TenantId;
        var answers = await _dbContext.BusinessKnowledgeAnswers
            .Include(x => x.Question)
            .Where(x => x.TenantId == tenantId && !string.IsNullOrWhiteSpace(x.AnswerText))
            .OrderBy(x => x.Question!.DisplayOrder)
            .Select(x => new
            {
                x.QuestionId,
                QuestionText = x.Question!.QuestionText,
                AnswerText = x.AnswerText
            })
            .ToListAsync();

        return Ok(new
        {
            tenantId,
            answeredCount = answers.Count,
            answers
        });
    }
}
