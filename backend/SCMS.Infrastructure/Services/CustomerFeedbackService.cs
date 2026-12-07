using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Core.Enums;
using SCMS.Infrastructure.Data;

namespace SCMS.Infrastructure.Services;

public class CustomerFeedbackService : ICustomerFeedbackService
{
    private readonly ScmsDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;

    public CustomerFeedbackService(ScmsDbContext dbContext, ICurrentUserService currentUser)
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

    private bool IsAdministrator => string.Equals(_currentUser.Role, "Administrator", StringComparison.Ordinal);
    private bool IsManager => string.Equals(_currentUser.Role, "Manager", StringComparison.Ordinal);
    private bool IsCashier => string.Equals(_currentUser.Role, "Cashier", StringComparison.Ordinal);

    private void EnsureReadAccess()
    {
        if (!IsAdministrator && !IsManager && !IsCashier)
            throw new UnauthorizedAccessException("Feedback access is not permitted for this role.");
    }

    private void EnsureManageAccess()
    {
        if (!IsAdministrator && !IsManager && !IsCashier)
            throw new UnauthorizedAccessException("Feedback access is not permitted for this role.");
    }

    public async Task<IEnumerable<CustomerFeedbackDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        EnsureReadAccess();

        var query = _dbContext.CustomerFeedback
            .Include(f => f.Customer)
            .Include(f => f.RecordedByUser)
            .OrderByDescending(f => f.CreatedAt)
            .AsQueryable();

        if (IsCashier)
            query = query.Where(f => f.RecordedBy == _currentUser.UserId);

        var feedback = await query.ToListAsync(cancellationToken);

        return feedback.Select(f => new CustomerFeedbackDto
        {
            FeedbackId = f.FeedbackId,
            CustomerId = f.CustomerId,
            CustomerName = f.Customer?.FullName ?? string.Empty,
            RecordedBy = f.RecordedBy,
            RecordedByName = f.RecordedByUser?.FullName ?? string.Empty,
            Rating = f.Rating,
            FeedbackText = f.FeedbackText,
            CreatedAt = f.CreatedAt
        }).ToList();
    }

    public async Task<CustomerFeedbackDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        EnsureReadAccess();

        var feedback = await _dbContext.CustomerFeedback
            .Include(f => f.Customer)
            .Include(f => f.RecordedByUser)
            .FirstOrDefaultAsync(f => f.FeedbackId == id, cancellationToken);

        if (feedback is null)
            return null;

        if (IsCashier && feedback.RecordedBy != _currentUser.UserId)
            return null;

        return new CustomerFeedbackDto
        {
            FeedbackId = feedback.FeedbackId,
            CustomerId = feedback.CustomerId,
            CustomerName = feedback.Customer?.FullName ?? string.Empty,
            RecordedBy = feedback.RecordedBy,
            RecordedByName = feedback.RecordedByUser?.FullName ?? string.Empty,
            Rating = feedback.Rating,
            FeedbackText = feedback.FeedbackText,
            CreatedAt = feedback.CreatedAt
        };
    }

    public async Task<CustomerFeedbackDto> CreateAsync(CreateCustomerFeedbackRequest request, CancellationToken cancellationToken = default)
    {
        EnsureManageAccess();

        if (string.IsNullOrWhiteSpace(request.FeedbackText))
            throw new ArgumentException("Feedback text is required");

        if (request.Rating.HasValue && (request.Rating.Value < 1 || request.Rating.Value > 5))
            throw new ArgumentException("Rating must be between 1 and 5");

        var customer = await _dbContext.Customers.FindAsync(new object[] { request.CustomerId }, cancellationToken);
        if (customer is null)
            throw new KeyNotFoundException($"Customer {request.CustomerId} not found");

        var feedback = new CustomerFeedback
        {
            FeedbackId = Guid.NewGuid(),
            CustomerId = request.CustomerId,
            Rating = request.Rating,
            FeedbackText = request.FeedbackText,
            RecordedBy = GetActorUserId(),
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.CustomerFeedback.Add(feedback);

            // Audit log: customer feedback created
            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "CustomerFeedbackCreated",
                EntityName = "CustomerFeedback",
                EntityId = feedback.FeedbackId,
                NewValues = $"Rating: {feedback.Rating}, FeedbackText: {feedback.FeedbackText.Substring(0, Math.Min(feedback.FeedbackText.Length, 200))}",
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);

            return new CustomerFeedbackDto
        {
            FeedbackId = feedback.FeedbackId,
            CustomerId = feedback.CustomerId,
            CustomerName = string.Empty,
            RecordedBy = feedback.RecordedBy,
            RecordedByName = string.Empty,
            Rating = feedback.Rating,
            FeedbackText = feedback.FeedbackText,
            CreatedAt = feedback.CreatedAt
        };
    }

    public async Task<IEnumerable<CustomerFeedbackDto>> GetByCustomerAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        EnsureReadAccess();

        var query = _dbContext.CustomerFeedback
            .Where(f => f.CustomerId == customerId)
            .Include(f => f.RecordedByUser)
            .OrderByDescending(f => f.CreatedAt)
            .AsQueryable();

        if (IsCashier)
            query = query.Where(f => f.RecordedBy == _currentUser.UserId);

        var feedback = await query.ToListAsync(cancellationToken);

        return feedback.Select(f => new CustomerFeedbackDto
        {
            FeedbackId = f.FeedbackId,
            CustomerId = f.CustomerId,
            CustomerName = string.Empty,
            RecordedBy = f.RecordedBy,
            RecordedByName = f.RecordedByUser?.FullName ?? string.Empty,
            Rating = f.Rating,
            FeedbackText = f.FeedbackText,
            CreatedAt = f.CreatedAt
        }).ToList();
    }

    public async Task<IEnumerable<CustomerFeedbackDto>> GetByRatingAsync(int? rating, CancellationToken cancellationToken = default)
    {
        EnsureReadAccess();

        IQueryable<CustomerFeedback> query = _dbContext.CustomerFeedback.Include(f => f.RecordedByUser);

        if (IsCashier)
            query = query.Where(f => f.RecordedBy == _currentUser.UserId);

        if (rating.HasValue)
        {
            query = query.Where(f => f.Rating == rating.Value);
        }

        var results = await query.OrderByDescending(f => f.CreatedAt).ToListAsync(cancellationToken);

        return results.Select(f => new CustomerFeedbackDto
        {
            FeedbackId = f.FeedbackId,
            CustomerId = f.CustomerId,
            CustomerName = string.Empty,
            RecordedBy = f.RecordedBy,
            RecordedByName = f.RecordedByUser?.FullName ?? string.Empty,
            Rating = f.Rating,
            FeedbackText = f.FeedbackText,
            CreatedAt = f.CreatedAt
        }).ToList();
    }
}