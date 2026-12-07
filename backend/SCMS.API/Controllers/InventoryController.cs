using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InventoryController : ControllerBase
{
    private readonly IInventoryService _inventoryService;

    public InventoryController(IInventoryService inventoryService)
    {
        _inventoryService = inventoryService;
    }

    [HttpGet]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(IEnumerable<StockMovementDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<StockMovementDto>>> GetStockMovements(
        Guid? productId = null,
        string? movementType = null,
        CancellationToken cancellationToken = default)
    {
        var movements = await _inventoryService.GetStockMovementsAsync(productId, movementType, cancellationToken);
        return Ok(movements);
    }

    [HttpGet("{productId}/current-stock")]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(StockLevelDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockLevelDto>> GetCurrentStock(Guid productId, CancellationToken cancellationToken = default)
    {
        var stockLevel = await _inventoryService.GetCurrentStockAsync(productId, cancellationToken);
        if (stockLevel.CurrentStock == 0)
        {
            // Check if product exists
            var productExists = await _inventoryService.GetStockMovementsAsync(productId, cancellationToken: cancellationToken);
            if (!productExists.Any())
                return NotFound($"Product {productId} not found or has no stock movements");
        }
        return Ok(stockLevel);
    }

    [HttpPost("adjustment")]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(AdjustmentResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AdjustmentResultDto>> RecordAdjustment(
        Guid productId,
        int quantityChange,
        string reason,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
            return BadRequest("Reason is required for inventory adjustment");

        var result = await _inventoryService.RecordAdjustmentAsync(productId, quantityChange, reason, cancellationToken);
        if (!result.Success)
            return BadRequest(result);

        return Ok(result);
    }
}