using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;

namespace SCMS.Application.Interfaces;

public interface ILoyaltyDiscountService
{
    Task<IEnumerable<LoyaltyDiscountDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<LoyaltyDiscountDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<LoyaltyDiscountDto> CreateAsync(CreateLoyaltyDiscountRequest request, CancellationToken cancellationToken = default);

    Task<LoyaltyDiscountDto> UpdateAsync(Guid id, CreateLoyaltyDiscountRequest request, CancellationToken cancellationToken = default);

    Task<LoyaltyDiscountDto> ActivateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<LoyaltyDiscountDto> DeactivateAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IEnumerable<LoyaltyDiscountDto>> GetByActiveStatusAsync(bool isActive, CancellationToken cancellationToken = default);

    Task<IEnumerable<LoyaltyDiscountDto>> GetValidForSaleAsync(Guid customerId, decimal saleAmount, CancellationToken cancellationToken = default);
}