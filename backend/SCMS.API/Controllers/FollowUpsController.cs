using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FollowUpsController : ControllerBase
{
    private readonly IFollowUpService _followUpService;

    public FollowUpsController(IFollowUpService followUpService)
    {
        _followUpService = followUpService;
    }

    [HttpGet]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(IEnumerable<FollowUpDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<FollowUpDto>>> GetAll(CancellationToken cancellationToken = default)
    {
        var followups = await _followUpService.GetAllAsync(cancellationToken);
        return Ok(followups);
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(FollowUpDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<FollowUpDto>> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        var followup = await _followUpService.GetByIdAsync(id, cancellationToken);
        if (followup is null)
            return NotFound();

        return Ok(followup);
    }

    [HttpPost]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(FollowUpDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<FollowUpDto>> Create(CreateFollowUpRequest request, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(request.Subject))
            return BadRequest("Subject is required");

        try
        {
            var followup = await _followUpService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = followup.FollowUpId }, followup);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(FollowUpDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<FollowUpDto>> Update(Guid id, CreateFollowUpRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var followup = await _followUpService.UpdateAsync(id, request, cancellationToken);
            return Ok(followup);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            await _followUpService.DeleteAsync(id, cancellationToken);
            return NoContent();
        }
        catch (KeyNotFoundException)
        {
            return NotFound();
        }
    }

    [HttpGet("customer/{customerId}")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(IEnumerable<FollowUpDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<FollowUpDto>>> GetByCustomer(Guid customerId, CancellationToken cancellationToken = default)
    {
        var followups = await _followUpService.GetByCustomerAsync(customerId, cancellationToken);
        return Ok(followups);
    }

    [HttpGet("status/{status}")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(IEnumerable<FollowUpDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<FollowUpDto>>> GetByStatus(string status, CancellationToken cancellationToken = default)
    {
        try
        {
            var followups = await _followUpService.GetByStatusAsync(status, cancellationToken);
            return Ok(followups);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("assigned-to/{userId}")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(IEnumerable<FollowUpDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<FollowUpDto>>> GetByAssignedTo(Guid userId, CancellationToken cancellationToken = default)
    {
        var followups = await _followUpService.GetByAssignedToAsync(userId, cancellationToken);
        return Ok(followups);
    }

    [HttpGet("due-before/{date}")]
    [Authorize(Roles = "Administrator,Manager")]
    [ProducesResponseType(typeof(IEnumerable<FollowUpDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<FollowUpDto>>> GetDueBefore(string date, CancellationToken cancellationToken = default)
    {
        if (!DateOnly.TryParse(date, out var dueDate))
            return BadRequest("Invalid date format");

        var followups = await _followUpService.GetByDueDateAsync(dueDate.ToDateTime(TimeOnly.MinValue), cancellationToken);
        return Ok(followups);
    }
}