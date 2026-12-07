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

public class FollowUpService : IFollowUpService
{
    private readonly ScmsDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;

    public FollowUpService(ScmsDbContext dbContext, ICurrentUserService currentUser)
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

    private void EnsureManageAccess()
    {
        if (!IsAdministrator && !IsManager)
            throw new UnauthorizedAccessException("Follow-up management is not permitted for this role.");
    }

    private static bool IsValidStatus(string status) => System.Enum.TryParse<FollowUpStatus>(status, true, out _);

    private static bool IsAllowedTransition(FollowUpStatus current, FollowUpStatus next)
    {
        if (current == next)
            return true;

        return current switch
        {
            FollowUpStatus.Open => next is FollowUpStatus.InProgress or FollowUpStatus.Completed or FollowUpStatus.Cancelled,
            FollowUpStatus.InProgress => next is FollowUpStatus.Completed or FollowUpStatus.Cancelled,
            _ => false
        };
    }

    public async Task<IEnumerable<FollowUpDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var followups = await _dbContext.FollowUps
            .Include(f => f.Customer)
            .Include(f => f.CreatedByUser)
            .Include(f => f.AssignedToUser)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(cancellationToken);

        return followups.Select(f => new FollowUpDto
        {
            FollowUpId = f.FollowUpId,
            CustomerId = f.CustomerId,
            CustomerName = f.Customer?.FullName ?? string.Empty,
            AssignedTo = f.AssignedTo,
            AssignedToName = f.AssignedToUser?.FullName ?? string.Empty,
            CreatedBy = f.CreatedBy,
            CreatedByName = f.CreatedByUser?.FullName ?? string.Empty,
            Subject = f.Subject,
            Description = f.Description,
            DueAt = f.DueAt,
            Status = f.Status.ToString(),
            CompletedAt = f.CompletedAt,
            CreatedAt = f.CreatedAt
        }).ToList();
    }

    public async Task<FollowUpDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var followup = await _dbContext.FollowUps
            .Include(f => f.Customer)
            .Include(f => f.CreatedByUser)
            .Include(f => f.AssignedToUser)
            .FirstOrDefaultAsync(f => f.FollowUpId == id, cancellationToken);

        if (followup is null)
            return null;

        return new FollowUpDto
        {
            FollowUpId = followup.FollowUpId,
            CustomerId = followup.CustomerId,
            CustomerName = followup.Customer?.FullName ?? string.Empty,
            AssignedTo = followup.AssignedTo,
            AssignedToName = followup.AssignedToUser?.FullName ?? string.Empty,
            CreatedBy = followup.CreatedBy,
            CreatedByName = followup.CreatedByUser?.FullName ?? string.Empty,
            Subject = followup.Subject,
            Description = followup.Description,
            DueAt = followup.DueAt,
            Status = followup.Status.ToString(),
            CompletedAt = followup.CompletedAt,
            CreatedAt = followup.CreatedAt
        };
    }

    public async Task<FollowUpDto> CreateAsync(CreateFollowUpRequest request, CancellationToken cancellationToken = default)
    {
        EnsureManageAccess();

        // Validate customer exists
        var customer = await _dbContext.Customers.FindAsync(new object[] { request.CustomerId }, cancellationToken);
        if (customer is null)
            throw new KeyNotFoundException($"Customer {request.CustomerId} not found");

        if (request.AssignedTo.HasValue)
        {
            var assignedUser = await _dbContext.Users.FindAsync(new object[] { request.AssignedTo.Value }, cancellationToken);
            if (assignedUser is null)
                throw new KeyNotFoundException($"Assigned user {request.AssignedTo.Value} not found");
        }

        // Validate status if provided
        FollowUpStatus status = FollowUpStatus.Open;
        if (!string.IsNullOrEmpty(request.Status))
        {
            if (!System.Enum.TryParse<FollowUpStatus>(request.Status, true, out status))
                throw new ArgumentException($"Invalid follow-up status: {request.Status}");
        }

        var followup = new FollowUp
        {
            FollowUpId = Guid.NewGuid(),
            CustomerId = request.CustomerId,
            AssignedTo = request.AssignedTo,
            CreatedBy = GetActorUserId(),
            Subject = request.Subject,
            Description = request.Description,
            DueAt = request.DueAt,
            Status = status,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.FollowUps.Add(followup);

            // Audit log: follow-up created
            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "FollowUpCreated",
                EntityName = "FollowUp",
                EntityId = followup.FollowUpId,
                NewValues = $"Subject: {followup.Subject}, Status: {followup.Status}",
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);

            await _dbContext.SaveChangesAsync(cancellationToken);

            return new FollowUpDto
        {
            FollowUpId = followup.FollowUpId,
            CustomerId = followup.CustomerId,
            CustomerName = customer?.FullName ?? string.Empty,
            AssignedTo = followup.AssignedTo,
            AssignedToName = followup.AssignedToUser?.FullName ?? string.Empty,
            CreatedBy = followup.CreatedBy,
            CreatedByName = followup.CreatedByUser?.FullName ?? string.Empty,
            Subject = followup.Subject,
            Description = followup.Description,
            DueAt = followup.DueAt,
            Status = followup.Status.ToString(),
            CompletedAt = followup.CompletedAt,
            CreatedAt = followup.CreatedAt
        };
    }

    public async Task<FollowUpDto> UpdateAsync(Guid id, CreateFollowUpRequest request, CancellationToken cancellationToken = default)
    {
        EnsureManageAccess();

        var followup = await _dbContext.FollowUps.FindAsync(new object[] { id }, cancellationToken);
        if (followup is null)
            throw new KeyNotFoundException($"Follow-up {id} not found");

        if (request.AssignedTo.HasValue)
        {
            var assignedUser = await _dbContext.Users.FindAsync(new object[] { request.AssignedTo.Value }, cancellationToken);
            if (assignedUser is null)
                throw new KeyNotFoundException($"Assigned user {request.AssignedTo.Value} not found");
            followup.AssignedTo = request.AssignedTo;
        }

        // Validate status if provided
        if (!string.IsNullOrEmpty(request.Status))
        {
            if (!System.Enum.TryParse<FollowUpStatus>(request.Status, true, out var newStatus))
                throw new ArgumentException($"Invalid follow-up status: {request.Status}");

            if (!IsAllowedTransition(followup.Status, newStatus))
                throw new ArgumentException($"Invalid status transition from {followup.Status} to {newStatus}");

            followup.Status = newStatus;
            if (newStatus == FollowUpStatus.Completed && followup.CompletedAt == null)
                followup.CompletedAt = DateTime.UtcNow;
            if (newStatus != FollowUpStatus.Completed)
                followup.CompletedAt = null;
        }

        if (request.DueAt.HasValue)
            followup.DueAt = request.DueAt.Value;

        if (!string.IsNullOrEmpty(request.Subject))
            followup.Subject = request.Subject;

        if (!string.IsNullOrEmpty(request.Description))
            followup.Description = request.Description;

        await _dbContext.SaveChangesAsync(cancellationToken);

            // Audit log: follow-up updated
            await _dbContext.AuditLogs.AddAsync(new AuditLog
            {
                AuditLogId = Guid.NewGuid(),
                ActorUserId = GetActorUserId(),
                Action = "FollowUpUpdated",
                EntityName = "FollowUp",
                EntityId = followup.FollowUpId,
                NewValues = $"Subject: {followup.Subject}, Status: {followup.Status}, DueAt: {followup.DueAt}",
                CreatedAt = DateTime.UtcNow
            }, cancellationToken);

            return new FollowUpDto
        {
            FollowUpId = followup.FollowUpId,
            CustomerId = followup.CustomerId,
            CustomerName = followup.Customer?.FullName ?? string.Empty,
            AssignedTo = followup.AssignedTo,
            AssignedToName = followup.AssignedToUser?.FullName ?? string.Empty,
            CreatedBy = followup.CreatedBy,
            CreatedByName = followup.CreatedByUser?.FullName ?? string.Empty,
            Subject = followup.Subject,
            Description = followup.Description,
            DueAt = followup.DueAt,
            Status = followup.Status.ToString(),
            CompletedAt = followup.CompletedAt,
            CreatedAt = followup.CreatedAt
        };
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (!IsAdministrator)
            throw new UnauthorizedAccessException("Only administrators can delete follow-ups.");

        var followup = await _dbContext.FollowUps.FindAsync(new object[] { id }, cancellationToken);
        if (followup is null)
            return false;

        _dbContext.FollowUps.Remove(followup);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task<IEnumerable<FollowUpDto>> GetByCustomerAsync(Guid customerId, CancellationToken cancellationToken = default)
    {
        var followups = await _dbContext.FollowUps
            .Where(f => f.CustomerId == customerId)
            .Include(f => f.CreatedByUser)
            .Include(f => f.AssignedToUser)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(cancellationToken);

        return followups.Select(f => new FollowUpDto
        {
            FollowUpId = f.FollowUpId,
            CustomerId = f.CustomerId,
            CustomerName = f.Customer?.FullName ?? string.Empty,
            AssignedTo = f.AssignedTo,
            AssignedToName = f.AssignedToUser?.FullName ?? string.Empty,
            CreatedBy = f.CreatedBy,
            CreatedByName = f.CreatedByUser?.FullName ?? string.Empty,
            Subject = f.Subject,
            Description = f.Description,
            DueAt = f.DueAt,
            Status = f.Status.ToString(),
            CompletedAt = f.CompletedAt,
            CreatedAt = f.CreatedAt
        }).ToList();
    }

    public async Task<IEnumerable<FollowUpDto>> GetByStatusAsync(string status, CancellationToken cancellationToken = default)
    {
        if (!System.Enum.TryParse<FollowUpStatus>(status, true, out _))
            throw new ArgumentException($"Invalid follow-up status: {status}");

        var statusEnum = (FollowUpStatus)System.Enum.Parse(typeof(FollowUpStatus), status);

        var followups = await _dbContext.FollowUps
            .Where(f => f.Status == statusEnum)
            .Include(f => f.Customer)
            .Include(f => f.CreatedByUser)
            .Include(f => f.AssignedToUser)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(cancellationToken);

        return followups.Select(f => new FollowUpDto
        {
            FollowUpId = f.FollowUpId,
            CustomerId = f.CustomerId,
            CustomerName = f.Customer?.FullName ?? string.Empty,
            AssignedTo = f.AssignedTo,
            AssignedToName = f.AssignedToUser?.FullName ?? string.Empty,
            CreatedBy = f.CreatedBy,
            CreatedByName = f.CreatedByUser?.FullName ?? string.Empty,
            Subject = f.Subject,
            Description = f.Description,
            DueAt = f.DueAt,
            Status = f.Status.ToString(),
            CompletedAt = f.CompletedAt,
            CreatedAt = f.CreatedAt
        }).ToList();
    }

    public async Task<IEnumerable<FollowUpDto>> GetByAssignedToAsync(Guid? userId, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.FollowUps
            .Include(f => f.Customer)
            .Include(f => f.CreatedByUser)
            .Include(f => f.AssignedToUser)
            .Where(f => f.AssignedTo == userId);

        var followups = await query.OrderByDescending(f => f.CreatedAt).ToListAsync(cancellationToken);

        return followups.Select(f => new FollowUpDto
        {
            FollowUpId = f.FollowUpId,
            CustomerId = f.CustomerId,
            CustomerName = f.Customer?.FullName ?? string.Empty,
            AssignedTo = f.AssignedTo,
            AssignedToName = f.AssignedToUser?.FullName ?? string.Empty,
            CreatedBy = f.CreatedBy,
            CreatedByName = f.CreatedByUser?.FullName ?? string.Empty,
            Subject = f.Subject,
            Description = f.Description,
            DueAt = f.DueAt,
            Status = f.Status.ToString(),
            CompletedAt = f.CompletedAt,
            CreatedAt = f.CreatedAt
        }).ToList();
    }

    public async Task<IEnumerable<FollowUpDto>> GetByDueDateAsync(DateTime? dueBefore, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.FollowUps.Where(f => f.DueAt <= dueBefore);

        var followups = await query
            .Include(f => f.Customer)
            .Include(f => f.CreatedByUser)
            .Include(f => f.AssignedToUser)
            .OrderBy(f => f.DueAt)
            .ToListAsync(cancellationToken);

        return followups.Select(f => new FollowUpDto
        {
            FollowUpId = f.FollowUpId,
            CustomerId = f.CustomerId,
            CustomerName = f.Customer?.FullName ?? string.Empty,
            AssignedTo = f.AssignedTo,
            AssignedToName = f.AssignedToUser?.FullName ?? string.Empty,
            CreatedBy = f.CreatedBy,
            CreatedByName = f.CreatedByUser?.FullName ?? string.Empty,
            Subject = f.Subject,
            Description = f.Description,
            DueAt = f.DueAt,
            Status = f.Status.ToString(),
            CompletedAt = f.CompletedAt,
            CreatedAt = f.CreatedAt
        }).ToList();
    }
}