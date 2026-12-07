using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReportsController : ControllerBase
{
    private readonly ISalesReportService _reportService;

    public ReportsController(ISalesReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("daily-sales/{date}")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(DailySalesReportDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DailySalesReportDto>> GetDailySales(string date, CancellationToken cancellationToken = default)
    {
        var report = await _reportService.GetDailySalesReportAsync(date, cancellationToken);
        return Ok(report);
    }

    [HttpGet("daily-sales")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(IEnumerable<DailySalesReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<DailySalesReportDto>>> GetDailySalesRange(string startDate, string endDate, CancellationToken cancellationToken = default)
    {
        var reports = await _reportService.GetDailySalesReportRangeAsync(startDate, endDate, cancellationToken);
        return Ok(reports);
    }

    [HttpGet("summary/{period}")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(SalesSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<SalesSummaryDto>> GetSummary(string period, CancellationToken cancellationToken = default)
    {
        var summary = await _reportService.GetSalesSummaryAsync(period, cancellationToken);
        return Ok(summary);
    }

    [HttpGet("payment-summary")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(PaymentSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentSummaryDto>> GetPaymentSummary(CancellationToken cancellationToken = default)
    {
        var summary = await _reportService.GetPaymentSummaryAsync(cancellationToken);
        return Ok(summary);
    }

    [HttpGet("product-sales")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(ProductSalesReportDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProductSalesReportDto>> GetProductSales(CancellationToken cancellationToken = default)
    {
        var report = await _reportService.GetProductSalesReportAsync(cancellationToken);
        return Ok(report);
    }

    [HttpGet("current-stock-report")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(CurrentStockReportDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CurrentStockReportDto>> GetCurrentStockReport(CancellationToken cancellationToken = default)
    {
        var report = await _reportService.GetCurrentStockReportAsync(cancellationToken);
        return Ok(report);
    }
}