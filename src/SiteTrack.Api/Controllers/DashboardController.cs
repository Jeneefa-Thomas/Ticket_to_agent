using Microsoft.AspNetCore.Mvc;
using SiteTrack.Api.Dtos;
using SiteTrack.Api.Services;

namespace SiteTrack.Api.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController(IProjectService projects) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<DashboardDto>> Get(CancellationToken cancellationToken)
    {
        return Ok(await projects.GetDashboardAsync(cancellationToken));
    }
}
