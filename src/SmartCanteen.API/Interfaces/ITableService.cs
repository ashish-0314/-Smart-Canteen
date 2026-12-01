using SmartCanteen.API.DTOs.Tables;

namespace SmartCanteen.API.Interfaces;

public interface ITableService
{
    Task<IReadOnlyList<TableResponse>> GetAdminTablesAsync(CancellationToken cancellationToken);
    Task<TableWithQrResponse> CreateTableAsync(TableRequest request, CancellationToken cancellationToken);
    Task<TableResponse> UpdateTableAsync(int tableId, TableRequest request, CancellationToken cancellationToken);
    Task<TableWithQrResponse> RotateQrAsync(int tableId, CancellationToken cancellationToken);
    Task DeleteTableAsync(int tableId, CancellationToken cancellationToken);
    Task<TableSessionResponse> ResolveQrAsync(string rawToken, CancellationToken cancellationToken);
}
