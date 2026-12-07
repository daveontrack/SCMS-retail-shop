using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class LoyaltyDiscountsController : ControllerBase
{
    private readonly ILoyaltyDiscountService _discountService;

    public LoyaltyDiscountsController(ILoyaltyDiscountService discountService)
    {
        _discountService = discountService;
    }

    [HttpGet]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(IEnumerable<LoyaltyDiscountDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<LoyaltyDiscountDto>>> GetAll(CancellationToken cancellationToken = default)
    {
        var discounts = await _discountService.GetAllAsync(cancellationToken);
        return Ok(discounts);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(LoyaltyDiscountDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LoyaltyDiscountDto>> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var discount = await _discountService.GetByIdAsync(id, cancellationToken);
        if (discount is null)
            return NotFound();

        return Ok(discount);
    }

    [HttpPost]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(LoyaltyDiscountDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LoyaltyDiscountDto>> Create(CreateLoyaltyDiscountRequest request, CancellationToken cancellationToken = default)
    {
        if (request.DiscountValue <= 0)
            return BadRequest("Discount value must be positive");

        if (request.MinimumPurchase < 0)
            return BadRequest("Minimum purchase cannot be negative");

        if (request.ValidFrom.HasValue && request.ValidUntil.HasValue && request.ValidFrom.Value > request.ValidUntil.Value)
            return BadRequest("Valid From must be before Valid Until");

        var discount = await _discountService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = discount.DiscountId }, discount);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(LoyaltyDiscountDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<LoyaltyDiscountDto>> Update(Guid id, CreateLoyaltyDiscountRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var discount = await _discountService.UpdateAsync(id, request, cancellationToken);
            return Ok(discount);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost("{id}/activate")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(LoyaltyDiscountDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LoyaltyDiscountDto>> Activate(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var discount = await _discountService.ActivateAsync(id, cancellationToken);
            return Ok(discount);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpPost("{id}/deactivate")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(LoyaltyDiscountDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LoyaltyDiscountDto>> Deactivate(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var discount = await _discountService.DeactivateAsync(id, cancellationToken);
            return Ok(discount);
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet("active")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(IEnumerable<LoyaltyDiscountDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<LoyaltyDiscountDto>>> GetActive(bool includeInactive = false, CancellationToken cancellationToken = default)
    {
        var discounts = await _discountService.GetByActiveStatusAsync(includeInactive, cancellationToken);
        return Ok(discounts);
    }

    [HttpGet("valid-for-sale")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(IEnumerable<LoyaltyDiscountDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<LoyaltyDiscountDto>>> GetValidForSale(Guid productId, decimal saleAmount, CancellationToken cancellationToken = default)
    {
        var discounts = await _discountService.GetValidForSaleAsync(productId, saleAmount, cancellationToken);
        return Ok(discounts);
    }
}