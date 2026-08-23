using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WhatsAppAIBusiness.Api.DTOs.Knowledge;
using WhatsAppAIBusiness.Api.Helpers;
using WhatsAppAIBusiness.Api.Services.Interfaces;

namespace WhatsAppAIBusiness.Api.Controllers;

[ApiController]
[Route("api/business-knowledge")]
[Authorize(Policy = "TenantOnly")]
public class BusinessKnowledgeController : ControllerBase
{
    private readonly IBusinessKnowledgeService _knowledgeService;
    private readonly CurrentUserHelper _currentUser;

    public BusinessKnowledgeController(IBusinessKnowledgeService knowledgeService, CurrentUserHelper currentUser)
    {
        _knowledgeService = knowledgeService;
        _currentUser = currentUser;
    }

    [HttpGet("questions")]
    public async Task<IActionResult> GetQuestions()
    {
        return Ok(await _knowledgeService.GetActiveQuestionsAsync(_currentUser.TenantId));
    }

    [HttpPost("answers")]
    public async Task<IActionResult> SaveAnswers(List<SaveAnswerDto> answers)
    {
        try
        {
            await _knowledgeService.SaveAnswersAsync(_currentUser.TenantId, answers);
            return Ok(new { message = "Answers saved successfully." });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("answers")]
    public async Task<IActionResult> GetAnswers()
    {
        return Ok(await _knowledgeService.GetAnswersAsync(_currentUser.TenantId));
    }

    [HttpGet("progress")]
    public async Task<IActionResult> GetProgress()
    {
        return Ok(await _knowledgeService.GetProgressAsync(_currentUser.TenantId));
    }
}

