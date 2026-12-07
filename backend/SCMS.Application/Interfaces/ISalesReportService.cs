using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SCMS.Application.DTOs;

namespace SCMS.Application.Interfaces;

public interface ISalesReportService
{
    Task<DailySalesReportDto> GetDailySalesReportAsync(string date, CancellationToken cancellationToken = default);

    Task<IEnumerable<DailySalesReportDto>> GetDailySalesReportRangeAsync(string startDate, string endDate, CancellationToken cancellationToken = default);

    Task<SalesSummaryDto> GetSalesSummaryAsync(string period, CancellationToken cancellationToken = default);

    Task<PaymentSummaryDto> GetPaymentSummaryAsync(CancellationToken cancellationToken = default);

    Task<ProductSalesReportDto> GetProductSalesReportAsync(CancellationToken cancellationToken = default);

    Task<CurrentStockReportDto> GetCurrentStockReportAsync(CancellationToken cancellationToken = default);
}