using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SalesController : ControllerBase
{
    private readonly ISaleService _saleService;

    public SalesController(ISaleService saleService)
    {
        _saleService = saleService;
    }

    [HttpGet]
    [Authorize(Roles = "Administrator,Manager,Cashier")]
    [ProducesResponseType(typeof(IEnumerable<SaleDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<SaleDto>>> GetAll(CancellationToken cancellationToken = default)
    {
        var sales = await _saleService.GetAllAsync(cancellationToken);
        return Ok(sales);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Administrator,Manager,Cashier")]
    [ProducesResponseType(typeof(SaleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SaleDto>> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var sale = await _saleService.GetByIdAsync(id, cancellationToken);
        if (sale is null)
            return NotFound();

        return Ok(sale);
    }

    [HttpPost]
    [Authorize(Roles = "Administrator,Manager,Cashier")]
    [ProducesResponseType(typeof(SaleDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<SaleDto>> Create(CreateSaleRequest request, CancellationToken cancellationToken = default)
    {
        var dto = await _saleService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = dto.SaleId }, dto);
    }

    [HttpPost("{id}/items")]
    [Authorize(Roles = "Administrator,Manager,Cashier")]
    [ProducesResponseType(typeof(SaleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SaleDto>> AddSaleItem(Guid id, CreateSaleItemRequest request, CancellationToken cancellationToken = default)
    {
        var dto = await _saleService.AddSaleItemAsync(id, request, cancellationToken);
        if (dto is null)
            return NotFound();

        return Ok(dto);
    }

    [HttpPost("{id}/items/remove")]
    [Authorize(Roles = "Administrator,Manager,Cashier")]
    [ProducesResponseType(typeof(SaleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SaleDto>> RemoveSaleItem(Guid id, RemoveSaleItemRequest request, CancellationToken cancellationToken = default)
    {
        var dto = await _saleService.RemoveSaleItemAsync(id, request, cancellationToken);
        if (dto is null)
            return NotFound();

        return Ok(dto);
    }

    [HttpPost("{id}/complete")]
    [Authorize(Roles = "Administrator,Manager,Cashier")]
    [ProducesResponseType(typeof(SaleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SaleDto>> CompleteSale(Guid id, CancellationToken cancellationToken = default)
    {
        var dto = await _saleService.CompleteSaleAsync(id, cancellationToken);
        if (dto is null)
            return NotFound();

        return Ok(dto);
    }

    [HttpPost("{id}/cancel")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(SaleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SaleDto>> CancelSale(Guid id, CancelSaleRequest request, CancellationToken cancellationToken = default)
    {
        var dto = await _saleService.CancelSaleAsync(id, request, cancellationToken);
        if (dto is null)
            return NotFound();

        return Ok(dto);
    }

    [HttpPost("{id}/payments")]
    [Authorize(Roles = "Administrator,Manager,Cashier")]
    [ProducesResponseType(typeof(SaleDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SaleDto>> RecordPayment(Guid id, CreatePaymentRequest request, CancellationToken cancellationToken = default)
    {
        var dto = await _saleService.RecordPaymentAsync(id, request, cancellationToken);
        if (dto is null)
            return NotFound();

        return Ok(dto);
    }

    [HttpGet("{id}/receipt")]
    [Authorize(Roles = "Administrator,Manager,Cashier")]
    [ProducesResponseType(typeof(ReceiptDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReceiptDto>> GetReceipt(Guid id, CancellationToken cancellationToken = default)
    {
        var sale = await _saleService.GetByIdAsync(id, cancellationToken);
        if (sale is null)
            return NotFound();

        // Build receipt DTO from sale data
        var totalPaid = sale.Payments.Sum(p => p.Amount);
        var outstandingBalance = sale.TotalAmount - totalPaid;
        var changeDue = totalPaid > sale.TotalAmount ? totalPaid - sale.TotalAmount : 0m;

        var receipt = new ReceiptDto
        {
            SaleId = sale.SaleId,
            SaleNumber = sale.SaleNumber,
            SaleDate = sale.CreatedAt,
            CompletedAt = sale.CompletedAt,
            CashierId = sale.CashierId,
            CashierName = sale.CashierName,
            CustomerId = sale.CustomerId,
            CustomerName = sale.CustomerName,
            SaleStatus = sale.SaleStatus,
            Items = sale.Items.Select(item => new ReceiptItemDto
            {
                ProductName = item.ProductName,
                Sku = item.Sku ?? string.Empty,
                Quantity = item.Quantity,
                Unit = item.Unit ?? "piece",
                UnitPrice = item.UnitPrice,
                LineTotal = item.LineTotal
            }).ToList(),
            Subtotal = sale.Subtotal,
            DiscountAmount = sale.DiscountAmount,
            TotalAmount = sale.TotalAmount,
            TotalPaid = totalPaid,
            OutstandingBalance = outstandingBalance,
            ChangeDue = changeDue,
            Payments = sale.Payments.Select(p => new ReceiptPaymentDto
            {
                PaymentMethod = p.PaymentMethod,
                Amount = p.Amount,
                ReferenceNumber = p.ReferenceNumber,
                PaidAt = p.PaidAt
            }).ToList()
        };

        return Ok(receipt);
    }
}