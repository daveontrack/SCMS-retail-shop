using SCMS.Application.DTOs;

namespace SCMS.Application.Interfaces;

public interface ISaleService
{
    Task<IEnumerable<SaleDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<SaleDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<SaleDto> CreateAsync(CreateSaleRequest request, CancellationToken cancellationToken = default);
    Task<SaleDto> AddSaleItemAsync(Guid saleId, CreateSaleItemRequest request, CancellationToken cancellationToken = default);
    Task<SaleDto> RemoveSaleItemAsync(Guid saleId, RemoveSaleItemRequest request, CancellationToken cancellationToken = default);
    Task<SaleDto> CompleteSaleAsync(Guid id, CancellationToken cancellationToken = default);
    Task<SaleDto> CancelSaleAsync(Guid id, CancelSaleRequest request, CancellationToken cancellationToken = default);
    Task<SaleDto> RecordPaymentAsync(Guid id, CreatePaymentRequest request, CancellationToken cancellationToken = default);
}