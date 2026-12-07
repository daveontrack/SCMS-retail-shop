using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Core.Enums;

namespace SCMS.Application.Interfaces;

public interface IPurchaseReceiptService
{
    Task<IEnumerable<PurchaseReceiptDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PurchaseReceiptDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PurchaseReceiptDto> CreateAsync(CreatePurchaseReceiptRequest request, CancellationToken cancellationToken = default);
    Task<PurchaseReceiptDto> PostReceiveAsync(Guid id, CancellationToken cancellationToken = default);
}