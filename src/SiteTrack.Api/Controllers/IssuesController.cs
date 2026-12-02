using Microsoft.AspNetCore.Mvc;
using SiteTrack.Api.Dtos;
using SiteTrack.Api.Services;

namespace SiteTrack.Api.Controllers;

[ApiController]
[Route("api/issues")]
public class IssuesController(IIssueService issues) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<IssueDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var issue = await issues.GetByIdAsync(id, cancellationToken);
        return issue is null ? NotFound() : Ok(issue);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<IssueDto>> Update(int id, UpdateIssueRequest request, CancellationToken cancellationToken)
    {
        var issue = await issues.UpdateAsync(id, request, cancellationToken);
        return issue is null ? NotFound() : Ok(issue);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        return await issues.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
    }
}
