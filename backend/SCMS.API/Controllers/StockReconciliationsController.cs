using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class StockReconciliationsController : ControllerBase
{
    private readonly IStockReconciliationService _reconciliationService;

    public StockReconciliationsController(IStockReconciliationService reconciliationService)
    {
        _reconciliationService = reconciliationService;
    }

    [HttpGet]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(IEnumerable<StockReconciliationDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<StockReconciliationDto>>> GetAll(CancellationToken cancellationToken = default)
    {
        var reconciliations = await _reconciliationService.GetAllAsync(cancellationToken);
        return Ok(reconciliations);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(StockReconciliationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<StockReconciliationDto>> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var reconciliation = await _reconciliationService.GetByIdAsync(id, cancellationToken);
        if (reconciliation is null)
            return NotFound();

        return Ok(reconciliation);
    }

    [HttpPost]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(StockReconciliationDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<StockReconciliationDto>> Create(CreateStockReconciliationRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var reconciliation = await _reconciliationService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = reconciliation.ReconciliationId }, reconciliation);
        }
        catch (KeyNotFoundException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpPost("{id}/post")]
    [Authorize(Roles = "Administrator,Manager,Inventory Staff")]
    [ProducesResponseType(typeof(StockReconciliationDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StockReconciliationDto>> Post(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var reconciliation = await _reconciliationService.PostAsync(id, cancellationToken);
            return Ok(reconciliation);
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
}