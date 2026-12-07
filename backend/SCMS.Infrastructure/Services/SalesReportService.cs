using System;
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

public class SalesReportService : ISalesReportService
{
    private readonly ScmsDbContext _dbContext;
    private readonly ICurrentUserService _currentUser;

    public SalesReportService(ScmsDbContext dbContext, ICurrentUserService currentUser)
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

    public async Task<DailySalesReportDto> GetDailySalesReportAsync(string date, CancellationToken cancellationToken = default)
    {
        if (!System.DateTime.TryParse(date, out var targetDate))
        {
            throw new System.ArgumentException("Invalid date format");
        }

        targetDate = DateTime.SpecifyKind(targetDate.Date, DateTimeKind.Utc);

        // Get completed sales for the date
        var startOfDay = targetDate;
        var endOfDay = targetDate.AddDays(1).AddTicks(-1);

        var sales = await _dbContext.Sales
            .Where(s => s.SaleStatus == SaleStatus.Completed && s.CreatedAt >= startOfDay && s.CreatedAt <= endOfDay)
            .Include(s => s.SaleItems)
            .Include(s => s.Payments)
            .ToListAsync(cancellationToken);

        var totalSalesAmount = sales.Sum(s => s.SaleItems.Sum(i => i.LineTotal));
        var totalDiscountAmount = sales.Sum(s => s.SaleItems.Sum(i => i.LineTotal)) - sales.Sum(s => s.TotalAmount);
        var totalPayments = sales.Sum(s => s.Payments.Sum(p => p.Amount));
        var outstandingBalance = sales.Sum(s => s.TotalAmount - s.Payments.Sum(p => p.Amount));
        var salesCount = sales.Count;

        return new DailySalesReportDto
        {
            Date = DateOnly.FromDateTime(targetDate),
            SalesCount = salesCount,
            TotalSalesAmount = totalSalesAmount,
            TotalDiscountAmount = totalDiscountAmount,
            TotalPaymentsReceived = totalPayments,
            OutstandingBalance = outstandingBalance,
            AverageSaleValue = salesCount > 0 ? totalSalesAmount / salesCount : 0m
        };
    }

    public async Task<IEnumerable<DailySalesReportDto>> GetDailySalesReportRangeAsync(string startDate, string endDate, CancellationToken cancellationToken = default)
    {
        if (!System.DateTime.TryParse(startDate, out var start) || !System.DateTime.TryParse(endDate, out var end))
        {
            throw new System.ArgumentException("Invalid date format");
        }

        start = DateTime.SpecifyKind(start.Date, DateTimeKind.Utc);
        end = DateTime.SpecifyKind(end.Date, DateTimeKind.Utc).AddDays(1).AddTicks(-1);

        var sales = await _dbContext.Sales
            .Where(s => s.SaleStatus == SaleStatus.Completed && s.CreatedAt >= start && s.CreatedAt <= end)
            .Include(s => s.SaleItems)
            .Include(s => s.Payments)
            .ToListAsync(cancellationToken);

        var groupedByDate = sales
            .GroupBy(s => s.CreatedAt.Date)
            .Select(g => new DailySalesReportDto
            {
                Date = DateOnly.FromDateTime(g.Key),
                SalesCount = g.Count(),
                TotalSalesAmount = g.Sum(s => s.SaleItems.Sum(i => i.LineTotal)),
                TotalDiscountAmount = g.Sum(s => s.SaleItems.Sum(i => i.LineTotal)) - g.Sum(s => s.TotalAmount),
                TotalPaymentsReceived = g.Sum(s => s.Payments.Sum(p => p.Amount)),
                OutstandingBalance = g.Sum(s => s.TotalAmount - s.Payments.Sum(p => p.Amount)),
                AverageSaleValue = g.Count() > 0 ? g.Sum(s => s.SaleItems.Sum(i => i.LineTotal)) / g.Count() : 0m
            })
            .OrderBy(d => d.Date)
            .ToList();

        return groupedByDate;
    }

    public async Task<SalesSummaryDto> GetSalesSummaryAsync(string period, CancellationToken cancellationToken = default)
    {
        // Get completed sales
        var sales = await _dbContext.Sales
            .Where(s => s.SaleStatus == SaleStatus.Completed)
            .Include(s => s.SaleItems)
            .Include(s => s.Payments)
            .ToListAsync(cancellationToken);

        int totalCompleted = sales.Count;
        int totalCancelled = await _dbContext.Sales.CountAsync(s => s.SaleStatus == SaleStatus.Cancelled, cancellationToken);
        var totalRevenue = sales.Sum(s => s.TotalAmount);
        decimal averageSaleValue = totalCompleted > 0 ? totalRevenue / totalCompleted : 0m;

        return new SalesSummaryDto
        {
            TotalCompletedSales = totalCompleted,
            TotalCancelledSales = totalCancelled,
            TotalRevenue = totalRevenue,
            AverageSaleValue = averageSaleValue
        };
    }

    public async Task<PaymentSummaryDto> GetPaymentSummaryAsync(CancellationToken cancellationToken = default)
    {
        // Get all completed sales with payments
        var sales = await _dbContext.Sales
            .Where(s => s.SaleStatus == SaleStatus.Completed)
            .Include(s => s.Payments)
            .ToListAsync(cancellationToken);

        var paymentMethods = new[] { "Cash", "BankTransfer", "Telebirr", "Chapa" };
        var totalPayments = sales.Sum(s => s.Payments.Sum(p => p.Amount));
        var totalsByMethod = new Dictionary<string, decimal>();

        foreach (var method in paymentMethods)
        {
            totalsByMethod[method] = sales.Sum(s => s.Payments.Where(p => p.PaymentMethod.ToString() == method).Sum(p => p.Amount));
        }

        // Calculate outstanding balances
        var outstandingBalance = sales.Sum(s => s.TotalAmount - s.Payments.Sum(p => p.Amount));

        return new PaymentSummaryDto
        {
            TotalPaymentsReceived = totalPayments,
            CashPayments = totalsByMethod.GetValueOrDefault("Cash", 0m),
            BankTransferPayments = totalsByMethod.GetValueOrDefault("BankTransfer", 0m),
            TelebirrPayments = totalsByMethod.GetValueOrDefault("Telebirr", 0m),
            ChapaPayments = totalsByMethod.GetValueOrDefault("Chapa", 0m),
            OutstandingBalances = outstandingBalance
        };
    }

    public async Task<ProductSalesReportDto> GetProductSalesReportAsync(CancellationToken cancellationToken = default)
    {
        // Get completed sales with items
        var sales = await _dbContext.Sales
            .Where(s => s.SaleStatus == SaleStatus.Completed)
            .Include(s => s.SaleItems)
            .ThenInclude(i => i.Product)
            .ToListAsync(cancellationToken);

        // Aggregate by product
        var productSales = sales
            .SelectMany(s => s.SaleItems)
            .GroupBy(i => i.ProductId)
            .Select(g => new ProductSalesReportDto.ProductSalesEntry
            {
                ProductId = g.Key,
                ProductName = g.First().Product?.ProductName ?? string.Empty,
                QuantitySold = g.Sum(i => i.Quantity),
                Revenue = g.Sum(i => i.LineTotal)
            })
            .OrderByDescending(p => p.Revenue)
            .ToList();

        var totalRevenue = productSales.Sum(p => p.Revenue);
        var totalItemsSold = productSales.Sum(p => p.QuantitySold);

        return new ProductSalesReportDto
        {
            Products = productSales,
            TotalRevenue = totalRevenue,
            TotalItemsSold = totalItemsSold,
            BestSellingProduct = productSales.FirstOrDefault()
        };
    }

    public async Task<CurrentStockReportDto> GetCurrentStockReportAsync(CancellationToken cancellationToken = default)
    {
        // Get all products and calculate current stock from StockMovements
        var products = await _dbContext.Products.ToListAsync(cancellationToken);

        var stockEntries = new List<CurrentStockReportDto.StockEntry>();

        foreach (var product in products)
        {
            // Calculate current stock from StockMovements
            int currentStock = 0;
            var movements = await _dbContext.StockMovements
                .Where(m => m.ProductId == product.ProductId)
                .ToListAsync(cancellationToken);

            currentStock = movements.Sum(m => m.QuantityChange);
            if (currentStock < 0) currentStock = 0;

            stockEntries.Add(new CurrentStockReportDto.StockEntry
            {
                ProductId = product.ProductId,
                ProductName = product.ProductName ?? string.Empty,
                CategoryName = product.Category?.CategoryName ?? string.Empty,
                Sku = product.Sku ?? string.Empty,
                CurrentStock = currentStock,
                ReorderLevel = product.ReorderLevel,
                IsLowStock = currentStock <= product.ReorderLevel
            });
        }

        int totalLowStock = stockEntries.Count(s => s.IsLowStock);

        return new CurrentStockReportDto
        {
            StockEntries = stockEntries,
            TotalProducts = products.Count,
            TotalLowStockItems = totalLowStock
        };
    }
}