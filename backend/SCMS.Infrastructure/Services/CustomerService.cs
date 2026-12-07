using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Infrastructure.Data;

namespace SCMS.Infrastructure.Services;

public class CustomerService : ICustomerService
{
    private readonly ScmsDbContext _dbContext;
    private readonly ICurrentUserService? _currentUser;

    public CustomerService(ScmsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public CustomerService(ScmsDbContext dbContext, ICurrentUserService currentUser)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
    }

    private Guid GetActorUserId()
    {
        if (_currentUser is not null && _currentUser.IsAuthenticated)
            return _currentUser.UserId;

        return Guid.Empty;
    }

    public async Task<IEnumerable<CustomerDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Customers
            .Where(c => c.IsActive)
            .Select(c => new CustomerDto
            {
                CustomerId = c.CustomerId,
                FullName = c.FullName,
                Phone = c.Phone,
                Email = c.Email,
                Address = c.Address,
                Notes = c.Notes,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<CustomerDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var customer = await _dbContext.Customers.FindAsync(new object[] { id }, cancellationToken);
        if (customer is null)
            return null;

        return new CustomerDto
        {
            CustomerId = customer.CustomerId,
            FullName = customer.FullName,
            Phone = customer.Phone,
            Email = customer.Email,
            Address = customer.Address,
            Notes = customer.Notes,
            IsActive = customer.IsActive,
            CreatedAt = customer.CreatedAt
        };
    }

    public async Task<CustomerDto> CreateAsync(CreateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var customer = new Customer
        {
            CustomerId = Guid.NewGuid(),
            FullName = request.FullName,
            Phone = request.Phone,
            Email = request.Email,
            Address = request.Address,
            Notes = request.Notes,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Customers.Add(customer);

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = GetActorUserId(),
            Action = "CustomerCreated",
            EntityName = "Customer",
            EntityId = customer.CustomerId,
            NewValues = $"FullName: {customer.FullName}, IsActive: {customer.IsActive}",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CustomerDto
        {
            CustomerId = customer.CustomerId,
            FullName = customer.FullName,
            Phone = customer.Phone,
            Email = customer.Email,
            Address = customer.Address,
            Notes = customer.Notes,
            IsActive = customer.IsActive,
            CreatedAt = customer.CreatedAt
        };
    }

    public async Task<bool> UpdateAsync(UpdateCustomerRequest request, CancellationToken cancellationToken = default)
    {
        var customer = await _dbContext.Customers.FindAsync(new object[] { request.CustomerId }, cancellationToken);
        if (customer is null)
            return false;

        customer.FullName = request.FullName;
        customer.Phone = request.Phone;
        customer.Email = request.Email;
        customer.Address = request.Address;
        customer.Notes = request.Notes;
        customer.IsActive = request.IsActive;

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = GetActorUserId(),
            Action = "CustomerUpdated",
            EntityName = "Customer",
            EntityId = customer.CustomerId,
            NewValues = $"FullName: {customer.FullName}, IsActive: {customer.IsActive}",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IEnumerable<FollowUpDto>> GetFollowUpsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var follows = await _dbContext.FollowUps
            .Where(f => f.CustomerId == id)
            .ToListAsync(cancellationToken);

        var dtos = new List<FollowUpDto>();
        foreach (var f in follows)
        {
            string? assignedToName = null;
            Guid? assignedToId = null;
            if (f.AssignedToUser != null)
            {
                assignedToId = f.AssignedToUser.UserId;
                assignedToName = f.AssignedToUser.FullName;
            }
            string createdByName = f.CreatedByUser.FullName;

            dtos.Add(new FollowUpDto
            {
                FollowUpId = f.FollowUpId,
                CustomerId = f.CustomerId,
                CustomerName = f.Customer != null ? f.Customer.FullName : string.Empty,
                AssignedTo = assignedToId,
                AssignedToName = assignedToName,
                CreatedBy = f.CreatedByUser.UserId,
                CreatedByName = createdByName,
                Subject = f.Subject,
                Description = f.Description,
                DueAt = f.DueAt,
                Status = f.Status.ToString(),
                CompletedAt = f.CompletedAt,
                CreatedAt = f.CreatedAt
            });
        }
        return dtos;
    }
}