using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;

namespace SCMS.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CustomerFeedbackController : ControllerBase
{
    private readonly ICustomerFeedbackService _feedbackService;

    public CustomerFeedbackController(ICustomerFeedbackService feedbackService)
    {
        _feedbackService = feedbackService;
    }

    [HttpGet]
    [Authorize(Roles = "Administrator,Manager,Cashier")]
    [ProducesResponseType(typeof(IEnumerable<CustomerFeedbackDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CustomerFeedbackDto>>> GetAll(CancellationToken cancellationToken = default)
    {
        try
        {
            var feedback = await _feedbackService.GetAllAsync(cancellationToken);
            return Ok(feedback);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
    }

    [HttpGet("{id}")]
    [Authorize(Roles = "Administrator,Manager,Cashier")]
    [ProducesResponseType(typeof(CustomerFeedbackDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerFeedbackDto>> GetById(Guid id, CancellationToken cancellationToken = default)
    {
        try
        {
            var feedback = await _feedbackService.GetByIdAsync(id, cancellationToken);
            if (feedback is null)
                return NotFound();

            return Ok(feedback);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
    }

    [HttpPost]
    [Authorize(Roles = "Administrator,Manager,Cashier")]
    [ProducesResponseType(typeof(CustomerFeedbackDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CustomerFeedbackDto>> Create(CreateCustomerFeedbackRequest request, CancellationToken cancellationToken = default)
    {
        if (request.Rating.HasValue && (request.Rating.Value < 1 || request.Rating.Value > 5))
            return BadRequest("Rating must be between 1 and 5");

        if (string.IsNullOrWhiteSpace(request.FeedbackText))
            return BadRequest("Feedback text is required");

        try
        {
            var feedback = await _feedbackService.CreateAsync(request, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = feedback.FeedbackId }, feedback);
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

    [HttpGet("customer/{customerId}")]
    [Authorize(Roles = "Administrator,Manager,Cashier")]
    [ProducesResponseType(typeof(IEnumerable<CustomerFeedbackDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CustomerFeedbackDto>>> GetByCustomer(Guid customerId, CancellationToken cancellationToken = default)
    {
        try
        {
            var feedback = await _feedbackService.GetByCustomerAsync(customerId, cancellationToken);
            return Ok(feedback);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
    }

    [HttpGet("rating/{rating}")]
    [Authorize(Roles = "Administrator,Manager,Cashier")]
    [ProducesResponseType(typeof(IEnumerable<CustomerFeedbackDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CustomerFeedbackDto>>> GetByRating(int rating, CancellationToken cancellationToken = default)
    {
        try
        {
            var feedback = await _feedbackService.GetByRatingAsync(rating, cancellationToken);
            return Ok(feedback);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Forbid(ex.Message);
        }
    }
}