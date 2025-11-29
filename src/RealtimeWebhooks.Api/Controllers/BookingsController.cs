using Microsoft.AspNetCore.Mvc;
using RealtimeWebhooks.Application.Services;
using RealtimeWebhooks.Shared.DTOs;
using System.ComponentModel.DataAnnotations;

namespace RealtimeWebhooks.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;
    private readonly ILogger<BookingsController> _logger;

    public BookingsController(IBookingService bookingService, ILogger<BookingsController> logger)
    {
        _bookingService = bookingService;
        _logger = logger;
    }

    [HttpPost]
    public async Task<ActionResult> CreateBooking(
        [FromBody] CreateBookingRequest request, 
        CancellationToken cancellationToken)
    {
        try
        {
            // Validate request
            var validationResults = request.Validate(new ValidationContext(request)).ToList();
            if (validationResults.Count > 0)
            {
                foreach (var error in validationResults)
                {
                    ModelState.AddModelError(error.MemberNames.FirstOrDefault() ?? string.Empty, error.ErrorMessage ?? "Invalid input");
                }
                return BadRequest(ModelState);
            }

            var booking = await _bookingService.CreateBookingAsync(request, cancellationToken);
            
            _logger.LogInformation("Created booking {BookingId} for customer {CustomerEmail}", 
                booking.Id, booking.CustomerEmail);

            return CreatedAtAction(
                nameof(GetBooking), 
                new { id = booking.Id }, 
                booking);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating booking for customer {CustomerEmail}", request.CustomerEmail);
            return StatusCode(500, "An error occurred while creating the booking.");
        }
    }

    [HttpGet]
    public async Task<ActionResult> GetBookings(CancellationToken cancellationToken)
    {
        try
        {
            var bookings = await _bookingService.GetAllBookingsAsync(cancellationToken);
            return Ok(bookings);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving bookings");
            return StatusCode(500, "An error occurred while retrieving bookings.");
        }
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult> GetBooking(Guid id, CancellationToken cancellationToken)
    {
        try
        {
            var booking = await _bookingService.GetBookingByIdAsync(id, cancellationToken);
            
            if (booking is null)
            {
                return NotFound($"Booking with ID {id} not found.");
            }

            return Ok(booking);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving booking {BookingId}", id);
            return StatusCode(500, "An error occurred while retrieving the booking.");
        }
    }
}