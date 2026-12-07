using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;

namespace SCMS.Application.Interfaces;

public interface IStockReconciliationService
{
    Task<IEnumerable<StockReconciliationDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<StockReconciliationDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<StockReconciliationDto> CreateAsync(CreateStockReconciliationRequest request, CancellationToken cancellationToken = default);

    Task<StockReconciliationDto> PostAsync(Guid id, CancellationToken cancellationToken = default);
}