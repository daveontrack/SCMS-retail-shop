using System;
using System.Collections.Generic;

namespace SCMS.Application.DTOs;

public class DashboardSummaryDto
{
    public decimal TotalRevenue { get; set; }
    public int TotalTransactions { get; set; }
    public int ActiveProductCount { get; set; }
    public int LowStockProductCount { get; set; }
    public IEnumerable<SaleDto>? RecentSales { get; set; }
}