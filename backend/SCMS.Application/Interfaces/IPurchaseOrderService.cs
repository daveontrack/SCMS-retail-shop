using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Core.Enums;

namespace SCMS.Application.Interfaces;

public interface IPurchaseOrderService
{
    Task<IEnumerable<PurchaseOrderDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> CreateAsync(CreatePurchaseOrderRequest request, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> UpdateAsync(Guid id, UpdatePurchaseOrderRequest request, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> AddItemAsync(Guid id, CreatePurchaseOrderItemRequest request, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> RemoveItemAsync(Guid id, Guid itemId, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> SubmitAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PurchaseOrderDto> CancelAsync(Guid id, CancelPurchaseOrderRequest request, CancellationToken cancellationToken = default);
}