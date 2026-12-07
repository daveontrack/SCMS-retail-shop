using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Core.Enums;
using SCMS.Infrastructure.Data;

namespace SCMS.Infrastructure.Services;

public class LoyaltyDiscountService : ILoyaltyDiscountService
{
    private readonly ScmsDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;

    public LoyaltyDiscountService(ScmsDbContext dbContext, ICurrentUserService currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Gets the authenticated actor user ID from the JWT claims.
    /// </summary>
    private Guid GetActorUserId()
    {
        if (!_currentUser.IsAuthenticated)
            throw new UnauthorizedAccessException("Authenticated user identity could not be resolved.");

        return _currentUser.UserId;
    }

    public async Task<IEnumerable<LoyaltyDiscountDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var discounts = await _dbContext.LoyaltyDiscounts
            .Include(d => d.Customer)
            .OrderByDescending(d => d.DiscountId)
            .ToListAsync(cancellationToken);

        return discounts.Select(d => new LoyaltyDiscountDto
        {
            DiscountId = d.DiscountId,
            CustomerId = d.CustomerId,
            CustomerName = d.Customer?.FullName ?? string.Empty,
            DiscountName = d.DiscountName,
            DiscountType = d.DiscountType.ToString(),
            DiscountValue = d.DiscountValue,
            MinimumPurchase = d.MinimumPurchase,
            IsActive = d.IsActive,
            ValidFrom = d.ValidFrom,
            ValidUntil = d.ValidUntil
        }).ToList();
    }

    public async Task<LoyaltyDiscountDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var discount = await _dbContext.LoyaltyDiscounts
            .Include(d => d.Customer)
            .FirstOrDefaultAsync(d => d.DiscountId == id, cancellationToken);

        if (discount is null)
            return null;

        return new LoyaltyDiscountDto
        {
            DiscountId = discount.DiscountId,
            CustomerId = discount.CustomerId,
            CustomerName = discount.Customer?.FullName ?? string.Empty,
            DiscountName = discount.DiscountName,
            DiscountType = discount.DiscountType.ToString(),
            DiscountValue = discount.DiscountValue,
            MinimumPurchase = discount.MinimumPurchase,
            IsActive = discount.IsActive,
            ValidFrom = discount.ValidFrom,
            ValidUntil = discount.ValidUntil
        };
    }

    public async Task<LoyaltyDiscountDto> CreateAsync(CreateLoyaltyDiscountRequest request, CancellationToken cancellationToken = default)
    {
        // Validate discount value
        if (request.DiscountValue <= 0)
            throw new System.ArgumentException("Discount value must be positive");

        if (!System.Enum.TryParse<DiscountType>(request.DiscountType, true, out var discountType))
            throw new System.ArgumentException("Invalid discount type");

        if (discountType == DiscountType.Percentage && request.DiscountValue > 100m)
            throw new System.ArgumentException("Percentage discount value cannot exceed 100");

        // Validate minimum purchase
        if (request.MinimumPurchase < 0)
            throw new System.ArgumentException("Minimum purchase cannot be negative");

        // Validate date range
        if (request.ValidFrom.HasValue && request.ValidUntil.HasValue && request.ValidFrom.Value > request.ValidUntil.Value)
            throw new System.ArgumentException("Valid From must be before Valid Until");

        if (request.CustomerId.HasValue)
        {
            var customer = await _dbContext.Customers.FindAsync(new object[] { request.CustomerId.Value }, cancellationToken);
            if (customer is null)
                throw new KeyNotFoundException($"Customer {request.CustomerId.Value} not found");
        }

        var discount = new LoyaltyDiscount
        {
            DiscountId = Guid.NewGuid(),
            CustomerId = request.CustomerId,
            DiscountName = request.DiscountName,
            DiscountType = discountType,
            DiscountValue = request.DiscountValue,
            MinimumPurchase = request.MinimumPurchase,
            IsActive = request.IsActive,
            ValidFrom = request.ValidFrom,
            ValidUntil = request.ValidUntil
        };

        _dbContext.LoyaltyDiscounts.Add(discount);

            // Audit log: loyalty discount created
            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "LoyaltyDiscountCreated",
                EntityName = "LoyaltyDiscount",
                EntityId = discount.DiscountId,
                NewValues = $"DiscountName: {discount.DiscountName}, Value: {discount.DiscountValue}, MinimumPurchase: {discount.MinimumPurchase}",
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);

            return new LoyaltyDiscountDto
        {
            DiscountId = discount.DiscountId,
            CustomerId = discount.CustomerId,
            CustomerName = discount.Customer?.FullName ?? string.Empty,
            DiscountName = discount.DiscountName,
            DiscountType = discount.DiscountType.ToString(),
            DiscountValue = discount.DiscountValue,
            MinimumPurchase = discount.MinimumPurchase,
            IsActive = discount.IsActive,
            ValidFrom = discount.ValidFrom,
            ValidUntil = discount.ValidUntil
        };
    }

    public async Task<LoyaltyDiscountDto> UpdateAsync(Guid id, CreateLoyaltyDiscountRequest request, CancellationToken cancellationToken = default)
    {
        var discount = await _dbContext.LoyaltyDiscounts.FindAsync(new object[] { id }, cancellationToken);
        if (discount is null)
            throw new KeyNotFoundException($"Loyalty discount {id} not found");

        // Validate discount value
        if (request.DiscountValue <= 0)
            throw new System.ArgumentException("Discount value must be positive");

        if (!System.Enum.TryParse<DiscountType>(request.DiscountType, true, out var updateDiscountType))
            throw new System.ArgumentException("Invalid discount type");

        if (updateDiscountType == DiscountType.Percentage && request.DiscountValue > 100m)
            throw new System.ArgumentException("Percentage discount value cannot exceed 100");

        // Validate minimum purchase
        if (request.MinimumPurchase < 0)
            throw new System.ArgumentException("Minimum purchase cannot be negative");

        // Validate date range
        if (request.ValidFrom.HasValue && request.ValidUntil.HasValue && request.ValidFrom.Value > request.ValidUntil.Value)
            throw new System.ArgumentException("Valid From must be before Valid Until");

        if (request.CustomerId.HasValue)
        {
            var customer = await _dbContext.Customers.FindAsync(new object[] { request.CustomerId.Value }, cancellationToken);
            if (customer is null)
                throw new KeyNotFoundException($"Customer {request.CustomerId.Value} not found");
        }

        discount.CustomerId = request.CustomerId;
        discount.DiscountName = request.DiscountName;
        discount.DiscountType = updateDiscountType;
        discount.DiscountValue = request.DiscountValue;
        discount.MinimumPurchase = request.MinimumPurchase;
        discount.IsActive = request.IsActive;
        discount.ValidFrom = request.ValidFrom;
        discount.ValidUntil = request.ValidUntil;

        // Audit log: loyalty discount updated
        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = GetActorUserId(),
            Action = "LoyaltyDiscountUpdated",
            EntityName = "LoyaltyDiscount",
            EntityId = discount.DiscountId,
            NewValues = $"DiscountName: {discount.DiscountName}, Value: {discount.DiscountValue}, IsActive: {discount.IsActive}",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new LoyaltyDiscountDto
        {
            DiscountId = discount.DiscountId,
            CustomerId = discount.CustomerId,
            CustomerName = discount.Customer?.FullName ?? string.Empty,
            DiscountName = discount.DiscountName,
            DiscountType = discount.DiscountType.ToString(),
            DiscountValue = discount.DiscountValue,
            MinimumPurchase = discount.MinimumPurchase,
            IsActive = discount.IsActive,
            ValidFrom = discount.ValidFrom,
            ValidUntil = discount.ValidUntil
        };
    }

    public async Task<LoyaltyDiscountDto> ActivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var discount = await _dbContext.LoyaltyDiscounts.FindAsync(new object[] { id }, cancellationToken);
        if (discount is null)
            throw new KeyNotFoundException($"Loyalty discount {id} not found");

        discount.IsActive = true;
        discount.ValidFrom = discount.ValidFrom ?? DateTime.UtcNow;

        // Audit log: loyalty discount activated
        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = GetActorUserId(),
            Action = "LoyaltyDiscountActivated",
            EntityName = "LoyaltyDiscount",
            EntityId = discount.DiscountId,
            NewValues = $"IsActive: true",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new LoyaltyDiscountDto
        {
            DiscountId = discount.DiscountId,
            CustomerId = discount.CustomerId,
            CustomerName = discount.Customer?.FullName ?? string.Empty,
            DiscountName = discount.DiscountName,
            DiscountType = discount.DiscountType.ToString(),
            DiscountValue = discount.DiscountValue,
            MinimumPurchase = discount.MinimumPurchase,
            IsActive = discount.IsActive,
            ValidFrom = discount.ValidFrom,
            ValidUntil = discount.ValidUntil
        };
    }

    public async Task<LoyaltyDiscountDto> DeactivateAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var discount = await _dbContext.LoyaltyDiscounts.FindAsync(new object[] { id }, cancellationToken);
        if (discount is null)
            throw new KeyNotFoundException($"Loyalty discount {id} not found");

        discount.IsActive = false;

        // Audit log: loyalty discount deactivated
        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = GetActorUserId(),
            Action = "LoyaltyDiscountDeactivated",
            EntityName = "LoyaltyDiscount",
            EntityId = discount.DiscountId,
            NewValues = $"IsActive: false",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new LoyaltyDiscountDto
        {
            DiscountId = discount.DiscountId,
            CustomerId = discount.CustomerId,
            CustomerName = discount.Customer?.FullName ?? string.Empty,
            DiscountName = discount.DiscountName,
            DiscountType = discount.DiscountType.ToString(),
            DiscountValue = discount.DiscountValue,
            MinimumPurchase = discount.MinimumPurchase,
            IsActive = discount.IsActive,
            ValidFrom = discount.ValidFrom,
            ValidUntil = discount.ValidUntil
        };
    }

    public async Task<IEnumerable<LoyaltyDiscountDto>> GetByActiveStatusAsync(bool isActive, CancellationToken cancellationToken = default)
    {
        var discounts = await _dbContext.LoyaltyDiscounts
            .Where(d => d.IsActive == isActive)
            .Include(d => d.Customer)
            .OrderByDescending(d => d.DiscountId)
            .ToListAsync(cancellationToken);

        return discounts.Select(d => new LoyaltyDiscountDto
        {
            DiscountId = d.DiscountId,
            CustomerId = d.CustomerId,
            CustomerName = d.Customer?.FullName ?? string.Empty,
            DiscountName = d.DiscountName,
            DiscountType = d.DiscountType.ToString(),
            DiscountValue = d.DiscountValue,
            MinimumPurchase = d.MinimumPurchase,
            IsActive = d.IsActive,
            ValidFrom = d.ValidFrom,
            ValidUntil = d.ValidUntil
        }).ToList();
    }

    public async Task<IEnumerable<LoyaltyDiscountDto>> GetValidForSaleAsync(Guid customerId, decimal saleAmount, CancellationToken cancellationToken = default)
    {
        // Get active discounts that are valid for this sale
        // If customerId has a value, include customer-specific discounts (where CustomerId matches)
        // and store-wide discounts (where CustomerId is null)
        // If customerId is Guid.Empty (anonymous sale), only include store-wide discounts (CustomerId is null)
        var validDiscounts = await _dbContext.LoyaltyDiscounts
            .Where(d => d.IsActive
                     && (!d.ValidFrom.HasValue || d.ValidFrom.Value <= DateTime.UtcNow)
                     && (!d.ValidUntil.HasValue || d.ValidUntil.Value >= DateTime.UtcNow)
                     && d.MinimumPurchase <= saleAmount
                     && (customerId == Guid.Empty
                         ? d.CustomerId == null
                         : d.CustomerId == customerId || d.CustomerId == null)
                     && d.DiscountValue > 0m
                     && (d.DiscountType != DiscountType.Percentage || d.DiscountValue <= 100m))
            .ToListAsync(cancellationToken);

        return validDiscounts.Select(d => new LoyaltyDiscountDto
        {
            DiscountId = d.DiscountId,
            CustomerId = d.CustomerId,
            CustomerName = d.Customer?.FullName ?? string.Empty,
            DiscountName = d.DiscountName,
            DiscountType = d.DiscountType.ToString(),
            DiscountValue = d.DiscountValue,
            MinimumPurchase = d.MinimumPurchase,
            IsActive = d.IsActive,
            ValidFrom = d.ValidFrom,
            ValidUntil = d.ValidUntil
        }).ToList();
    }
}