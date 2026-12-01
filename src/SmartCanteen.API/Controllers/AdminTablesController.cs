using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartCanteen.API.DTOs.Tables;
using SmartCanteen.API.Interfaces;
using SmartCanteen.API.Security;

namespace SmartCanteen.API.Controllers;

[ApiController]
[Authorize(Roles = AppRoles.Admin)]
[Route("api/admin/tables")]
public sealed class AdminTablesController(ITableService tableService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TableResponse>>> List(CancellationToken cancellationToken) =>
        Ok(await tableService.GetAdminTablesAsync(cancellationToken));

    [HttpPost]
    public async Task<ActionResult<TableWithQrResponse>> Create(
        TableRequest request,
        CancellationToken cancellationToken)
    {
        var created = await tableService.CreateTableAsync(request, cancellationToken);
        return Created($"/api/admin/tables/{created.Table.TableId}", created);
    }

    [HttpPut("{tableId:int}")]
    public async Task<ActionResult<TableResponse>> Update(
        int tableId,
        TableRequest request,
        CancellationToken cancellationToken) =>
        Ok(await tableService.UpdateTableAsync(tableId, request, cancellationToken));

    [HttpPost("{tableId:int}/rotate-qr")]
    public async Task<ActionResult<TableWithQrResponse>> RotateQr(
        int tableId,
        CancellationToken cancellationToken) =>
        Ok(await tableService.RotateQrAsync(tableId, cancellationToken));

    [HttpDelete("{tableId:int}")]
    public async Task<IActionResult> Delete(int tableId, CancellationToken cancellationToken)
    {
        await tableService.DeleteTableAsync(tableId, cancellationToken);
        return NoContent();
    }
}
