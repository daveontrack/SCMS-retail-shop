using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Infrastructure.Data;

namespace SCMS.Infrastructure.Services;

public class CategoryService : ICategoryService
{
    private readonly ScmsDbContext _dbContext;
    private readonly ICurrentUserService? _currentUser;

    public CategoryService(ScmsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public CategoryService(ScmsDbContext dbContext, ICurrentUserService currentUser)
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

    public async Task<IEnumerable<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Categories
            .Where(c => c.IsActive)
            .Select(c => new CategoryDto
            {
                CategoryId = c.CategoryId,
                CategoryName = c.CategoryName,
                Description = c.Description,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<CategoryDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories.FindAsync(new object[] { id }, cancellationToken);
        if (category is null)
            return null;

        return new CategoryDto
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            Description = category.Description,
            IsActive = category.IsActive,
            CreatedAt = category.CreatedAt
        };
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = new Category
        {
            CategoryId = Guid.NewGuid(),
            CategoryName = request.CategoryName,
            Description = request.Description,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        _dbContext.Categories.Add(category);

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = GetActorUserId(),
            Action = "CategoryCreated",
            EntityName = "Category",
            EntityId = category.CategoryId,
            NewValues = $"CategoryName: {category.CategoryName}, IsActive: {category.IsActive}",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new CategoryDto
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            Description = category.Description,
            IsActive = category.IsActive,
            CreatedAt = category.CreatedAt
        };
    }

    public async Task<bool> UpdateAsync(UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await _dbContext.Categories.FindAsync(new object[] { request.CategoryId }, cancellationToken);
        if (category is null)
            return false;

        category.CategoryName = request.CategoryName;
        category.Description = request.Description;
        // Note: UpdateCategoryRequest does not have IsActive, so we don't update it

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = GetActorUserId(),
            Action = "CategoryUpdated",
            EntityName = "Category",
            EntityId = category.CategoryId,
            NewValues = $"CategoryName: {category.CategoryName}",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }
}