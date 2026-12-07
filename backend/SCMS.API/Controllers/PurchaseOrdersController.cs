using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PurchaseOrdersController : ControllerBase
{
    private readonly IPurchaseOrderService _poService;

    public PurchaseOrdersController(IPurchaseOrderService poService)
    {
        _poService = poService;
    }

    [HttpGet]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(IEnumerable<PurchaseOrderDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<PurchaseOrderDto>>> GetAll(CancellationToken cancellationToken = default)
    {
        var pos = await _poService.GetAllAsync(cancellationToken);
        return Ok(pos);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(PurchaseOrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PurchaseOrderDto>> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var po = await _poService.GetByIdAsync(id, cancellationToken);
        if (po is null)
            return NotFound();

        return Ok(po);
    }

    [HttpPost]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(PurchaseOrderDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<PurchaseOrderDto>> Create(CreatePurchaseOrderRequest request, CancellationToken cancellationToken = default)
    {
        var po = await _poService.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = po.PurchaseOrderId }, po);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(PurchaseOrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PurchaseOrderDto>> Update(Guid id, UpdatePurchaseOrderRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var po = await _poService.UpdateAsync(id, request, cancellationToken);
            return Ok(po);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("{id}/items")]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(PurchaseOrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PurchaseOrderDto>> AddItem(Guid id, CreatePurchaseOrderItemRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var po = await _poService.AddItemAsync(id, request, cancellationToken);
            return Ok(po);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("{id}/items/remove")]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(PurchaseOrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PurchaseOrderDto>> RemoveItem(Guid id, Guid itemId, CancellationToken cancellationToken = default)
    {
        try
        {
            var po = await _poService.RemoveItemAsync(id, itemId, cancellationToken);
            return Ok(po);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("{id}/submit")]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(PurchaseOrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PurchaseOrderDto>> Submit(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var po = await _poService.SubmitAsync(id, cancellationToken);
            return Ok(po);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("{id}/cancel")]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(PurchaseOrderDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PurchaseOrderDto>> Cancel(Guid id, CancelPurchaseOrderRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var po = await _poService.CancelAsync(id, request, cancellationToken);
            return Ok(po);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}