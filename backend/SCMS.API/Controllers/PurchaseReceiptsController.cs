using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PurchaseReceiptsController : ControllerBase
{
    private readonly IPurchaseReceiptService _prService;

    public PurchaseReceiptsController(IPurchaseReceiptService prService)
    {
        _prService = prService;
    }

    [HttpGet]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(IEnumerable<PurchaseReceiptDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<PurchaseReceiptDto>>> GetAll(CancellationToken cancellationToken = default)
    {
        var receipts = await _prService.GetAllAsync(cancellationToken);
        return Ok(receipts);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(PurchaseReceiptDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PurchaseReceiptDto>> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var receipt = await _prService.GetByIdAsync(id, cancellationToken);
        if (receipt is null)
            return NotFound();

        return Ok(receipt);
    }

    [HttpPost]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(PurchaseReceiptDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<PurchaseReceiptDto>> Create(CreatePurchaseReceiptRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var receipt = await _prService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = receipt.PurchaseReceiptId }, receipt);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("{id}/post-receive")]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(PurchaseReceiptDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PurchaseReceiptDto>> PostReceive(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var receipt = await _prService.PostReceiveAsync(id, cancellationToken);
            return Ok(receipt);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
    }
}