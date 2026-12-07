using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DashboardController : ControllerBase
{
    private readonly ISalesReportService _reportService;
    private readonly IProductService _productService;
    private readonly IInventoryService _inventoryService;
    private readonly ISaleService _saleService;

    public DashboardController(ISalesReportService reportService, IProductService productService, IInventoryService inventoryService, ISaleService saleService)
    {
        _reportService = reportService;
        _productService = productService;
        _inventoryService = inventoryService;
        _saleService = saleService;
    }

    [HttpGet("summary")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(DashboardSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(CancellationToken cancellationToken = default)
    {
        // Total revenue from completed sales (excluding cancelled)
        var revenue = await _saleService.GetAllAsync(cancellationToken);
        decimal totalRevenue = revenue
            .Where(s => s.SaleStatus == "Completed")
            .Sum(s => s.TotalAmount);

        // Total completed transactions
        int totalTransactions = revenue.Count(s => s.SaleStatus == "Completed");

        // Active product count and low-stock product count use authoritative movement-derived stock.
        var allProducts = await _productService.GetAllAsync(cancellationToken);
        int activeProductCount = allProducts.Count(p => p.IsActive);
        int lowStockCount = allProducts.Count(p => p.IsActive && p.CurrentStock <= p.ReorderLevel);

        // Recent sales (last 5 completed sales)
        var recentSales = revenue
            .Where(s => s.SaleStatus == "Completed")
            .OrderByDescending(s => s.CompletedAt)
            .Take(5)
            .ToList();

        var summary = new DashboardSummaryDto
        {
            TotalRevenue = totalRevenue,
            TotalTransactions = totalTransactions,
            ActiveProductCount = activeProductCount,
            LowStockProductCount = lowStockCount,
            RecentSales = recentSales
        };

        return Ok(summary);
    }

    private Dictionary<Guid, int> lowStockGroupByProduct(IEnumerable<StockMovementDto> movements)
    {
        var result = new Dictionary<Guid, int>();
        foreach (var movement in movements)
        {
            if (!result.ContainsKey(movement.ProductId))
                result[movement.ProductId] = 0;
            result[movement.ProductId] += movement.QuantityChange;
        }
        return result;
    }
}