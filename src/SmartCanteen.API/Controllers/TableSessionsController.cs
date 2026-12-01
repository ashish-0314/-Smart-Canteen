using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SmartCanteen.API.DTOs.Tables;
using SmartCanteen.API.Interfaces;

namespace SmartCanteen.API.Controllers;

[ApiController]
[AllowAnonymous]
[EnableRateLimiting("QrResolve")]
[Route("api/table-sessions")]
public sealed class TableSessionsController(ITableService tableService) : ControllerBase
{
    [HttpPost("resolve")]
    public async Task<ActionResult<TableSessionResponse>> Resolve(
        ResolveTableQrRequest request,
        CancellationToken cancellationToken) =>
        Ok(await tableService.ResolveQrAsync(request.Token, cancellationToken));
}
