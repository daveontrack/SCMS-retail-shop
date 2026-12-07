using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Core.Enums;

namespace SCMS.Application.Interfaces;

public interface IInventoryService
{
    Task<IEnumerable<StockMovementDto>> GetStockMovementsAsync(
        Guid? productId = null,
        string? movementType = null,
        CancellationToken cancellationToken = default);

    Task<StockLevelDto> GetCurrentStockAsync(Guid productId, CancellationToken cancellationToken = default);

    Task<AdjustmentResultDto> RecordAdjustmentAsync(
        Guid productId,
        int quantityChange,
        string reason,
        CancellationToken cancellationToken = default);
}