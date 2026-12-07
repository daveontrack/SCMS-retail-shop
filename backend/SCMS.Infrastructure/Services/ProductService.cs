using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Infrastructure.Data;

namespace SCMS.Infrastructure.Services;

public class ProductService : IProductService
{
    private readonly ScmsDbContext _dbContext;
    private readonly ICurrentUserService? _currentUser;

    public ProductService(ScmsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public ProductService(ScmsDbContext dbContext, ICurrentUserService currentUser)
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

    private static int NormalizeStock(int stock) => stock < 0 ? 0 : stock;

    private async Task<Dictionary<Guid, int>> GetStockByProductAsync(IEnumerable<Guid> productIds, CancellationToken cancellationToken)
    {
        var ids = productIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<Guid, int>();

        var rows = await _dbContext.StockMovements
            .Where(m => ids.Contains(m.ProductId))
            .GroupBy(m => m.ProductId)
            .Select(g => new { ProductId = g.Key, Stock = g.Sum(m => m.QuantityChange) })
            .ToListAsync(cancellationToken);

        return rows.ToDictionary(x => x.ProductId, x => NormalizeStock(x.Stock));
    }

    private async Task<int> GetStockAsync(Guid productId, CancellationToken cancellationToken)
    {
        var stock = await _dbContext.StockMovements
            .Where(m => m.ProductId == productId)
            .SumAsync(m => (int?)m.QuantityChange, cancellationToken) ?? 0;

        return NormalizeStock(stock);
    }

    public async Task<IEnumerable<ProductDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var products = await _dbContext.Products
            .Include(p => p.Category)
            .Where(p => p.IsActive)
            .ToListAsync(cancellationToken);

        var stockByProduct = await GetStockByProductAsync(products.Select(p => p.ProductId), cancellationToken);

        return products.Select(p => new ProductDto
        {
            ProductId = p.ProductId,
            CategoryId = p.CategoryId,
            CategoryName = p.Category?.CategoryName,
            Sku = p.Sku,
            ProductName = p.ProductName,
            Description = p.Description,
            SellingPrice = p.SellingPrice,
            Unit = p.Unit,
            ReorderLevel = p.ReorderLevel,
            CurrentStock = stockByProduct.GetValueOrDefault(p.ProductId, 0),
            IsActive = p.IsActive,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        }).ToList();
    }

    public async Task<ProductDto?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products.FindAsync(new object[] { id }, cancellationToken);
        if (product is null)
            return null;

        return new ProductDto
        {
            ProductId = product.ProductId,
            CategoryId = product.CategoryId,
            Sku = product.Sku,
            ProductName = product.ProductName,
            Description = product.Description,
            SellingPrice = product.SellingPrice,
            Unit = product.Unit,
            ReorderLevel = product.ReorderLevel,
            CurrentStock = await GetStockAsync(product.ProductId, cancellationToken),
            IsActive = product.IsActive,
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.UpdatedAt
        };
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = new Product
        {
            ProductId = Guid.NewGuid(),
            CategoryId = request.CategoryId,
            Sku = request.Sku,
            ProductName = request.ProductName,
            Description = request.Description,
            SellingPrice = request.SellingPrice,
            Unit = request.Unit,
            ReorderLevel = request.ReorderLevel,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _dbContext.Products.Add(product);

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = GetActorUserId(),
            Action = "ProductCreated",
            EntityName = "Product",
            EntityId = product.ProductId,
            NewValues = $"Sku: {product.Sku}, ProductName: {product.ProductName}, SellingPrice: {product.SellingPrice}",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return new ProductDto
        {
            ProductId = product.ProductId,
            CategoryId = product.CategoryId,
            Sku = product.Sku,
            ProductName = product.ProductName,
            Description = product.Description,
            SellingPrice = product.SellingPrice,
            Unit = product.Unit,
            ReorderLevel = product.ReorderLevel,
            CurrentStock = 0,
            IsActive = product.IsActive,
            CreatedAt = product.CreatedAt,
            UpdatedAt = product.UpdatedAt
        };
    }

    public async Task<bool> UpdateAsync(UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products.FindAsync(new object[] { request.ProductId }, cancellationToken);
        if (product is null)
            return false;

        var oldValues = $"Sku: {product.Sku}, ProductName: {product.ProductName}, SellingPrice: {product.SellingPrice}, IsActive: {product.IsActive}";

        product.CategoryId = request.CategoryId;
        product.Sku = request.Sku;
        product.ProductName = request.ProductName;
        product.Description = request.Description;
        product.SellingPrice = request.SellingPrice;
        product.Unit = request.Unit;
        product.ReorderLevel = request.ReorderLevel;
        product.IsActive = request.IsActive;
        product.UpdatedAt = DateTime.UtcNow;

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = GetActorUserId(),
            Action = "ProductUpdated",
            EntityName = "Product",
            EntityId = product.ProductId,
            OldValues = oldValues,
            NewValues = $"Sku: {product.Sku}, ProductName: {product.ProductName}, SellingPrice: {product.SellingPrice}, IsActive: {product.IsActive}",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<bool> ToggleStatusAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _dbContext.Products.FindAsync(new object[] { id }, cancellationToken);
        if (product is null)
            return false;

        product.IsActive = !product.IsActive;
        product.UpdatedAt = DateTime.UtcNow;

        await _dbContext.AuditLogs.AddAsync(new AuditLog
        {
            AuditLogId = Guid.NewGuid(),
            ActorUserId = GetActorUserId(),
            Action = "ProductStatusToggled",
            EntityName = "Product",
            EntityId = product.ProductId,
            NewValues = $"IsActive: {product.IsActive}",
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);

        await _dbContext.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IEnumerable<ProductDto>> SearchAsync(string searchTerm, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(searchTerm))
            return await GetAllAsync(cancellationToken);

        var products = await _dbContext.Products
            .Where(p => p.IsActive && (p.ProductName.Contains(searchTerm) || p.Sku.Contains(searchTerm)))
            .ToListAsync(cancellationToken);

        var stockByProduct = await GetStockByProductAsync(products.Select(p => p.ProductId), cancellationToken);

        return products.Select(p => new ProductDto
        {
            ProductId = p.ProductId,
            CategoryId = p.CategoryId,
            CategoryName = p.Category?.CategoryName,
            Sku = p.Sku,
            ProductName = p.ProductName,
            Description = p.Description,
            SellingPrice = p.SellingPrice,
            Unit = p.Unit,
            ReorderLevel = p.ReorderLevel,
            CurrentStock = stockByProduct.GetValueOrDefault(p.ProductId, 0),
            IsActive = p.IsActive,
            CreatedAt = p.CreatedAt,
            UpdatedAt = p.UpdatedAt
        }).ToList();
    }
}