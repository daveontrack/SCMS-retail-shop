using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Infrastructure.Data;

namespace SCMS.Infrastructure.Services;

public class EmployeeService : IEmployeeService
{
    private readonly ScmsDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ICurrentUserService? _currentUser;

    public EmployeeService(ScmsDbContext dbContext, IPasswordHasher passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    public EmployeeService(ScmsDbContext dbContext, IPasswordHasher passwordHasher, ICurrentUserService currentUser)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _currentUser = currentUser;
    }

    private Guid GetActorUserId()
    {
        if (_currentUser is not null && _currentUser.IsAuthenticated)
            return _currentUser.UserId;

        return Guid.Empty;
    }

    public async Task<IEnumerable<EmployeeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users
            .Where(u => u.IsActive)
            .Select(u => new EmployeeDto
            {
                UserId = u.UserId,
                RoleId = u.RoleId,
                RoleName = u.Role != null ? u.Role.RoleName : string.Empty,
                Username = u.Username,
                FullName = u.FullName,
                Phone = u.Phone,
                Email = u.Email,
                IsActive = u.IsActive,
                CreatedAt = u.CreatedAt,
                UpdatedAt = u.UpdatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<EmployeeDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FindAsync(new object[] { id }, cancellationToken);
        if (user is null)
            return null;

        return new EmployeeDto
        {
            UserId = user.UserId,
            RoleId = user.RoleId,
            RoleName = user.Role != null ? user.Role.RoleName : string.Empty,
            Username = user.Username,
            FullName = user.FullName,
            Phone = user.Phone,
            Email = user.Email,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        var user = new User
        {
            UserId = Guid.NewGuid(),
            RoleId = request.RoleId,
            Username = request.Username,
            PasswordHash = _passwordHasher.HashPassword(request.Password),
            FullName = request.FullName,
            Phone = request.Phone,
            Email = request.Email,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _dbContext.Users.Add(user);

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = GetActorUserId(),
            Action = "EmployeeCreated",
            EntityName = "User",
            EntityId = user.UserId,
            NewValues = $"Username: {user.Username}, RoleId: {user.RoleId}, IsActive: {user.IsActive}",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new EmployeeDto
        {
            UserId = user.UserId,
            RoleId = user.RoleId,
            RoleName = user.Role != null ? user.Role.RoleName : string.Empty,
            Username = user.Username,
            FullName = user.FullName,
            Phone = user.Phone,
            Email = user.Email,
            IsActive = user.IsActive,
            CreatedAt = user.CreatedAt,
            UpdatedAt = user.UpdatedAt
        };
    }

    public async Task<bool> UpdateAsync(UpdateEmployeeRequest request, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FindAsync(new object[] { request.UserId }, cancellationToken);
        if (user is null)
            return false;

        user.Username = request.Username;
        user.FullName = request.FullName;
        user.Phone = request.Phone;
        user.Email = request.Email;
        user.RoleId = request.RoleId;
        user.IsActive = request.IsActive;
        user.UpdatedAt = DateTime.UtcNow;

        if (!string.IsNullOrEmpty(request.Password))
        {
            user.PasswordHash = _passwordHasher.HashPassword(request.Password);
        }

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = GetActorUserId(),
            Action = "EmployeeUpdated",
            EntityName = "User",
            EntityId = user.UserId,
            NewValues = $"Username: {user.Username}, RoleId: {user.RoleId}, IsActive: {user.IsActive}",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ToggleStatusAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var user = await _dbContext.Users.FindAsync(new object[] { id }, cancellationToken);
        if (user is null)
            return false;

        user.IsActive = !user.IsActive;
        user.UpdatedAt = DateTime.UtcNow;

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = GetActorUserId(),
            Action = "EmployeeStatusToggled",
            EntityName = "User",
            EntityId = user.UserId,
            NewValues = $"IsActive: {user.IsActive}",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}