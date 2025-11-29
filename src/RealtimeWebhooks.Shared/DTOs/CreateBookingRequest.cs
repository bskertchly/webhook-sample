using System.ComponentModel.DataAnnotations;

namespace RealtimeWebhooks.Shared.DTOs;

public record CreateBookingRequest(
    [Required, EmailAddress] string CustomerEmail,
    [Required] DateTimeOffset Start,
    [Required] DateTimeOffset End)
{
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Start >= End)
        {
            yield return new ValidationResult("Start time must be before end time.", 
                new[] { nameof(Start), nameof(End) });
        }

        if (Start <= DateTimeOffset.UtcNow.AddMinutes(-5))
        {
            yield return new ValidationResult("Start time must be in the future.", 
                new[] { nameof(Start) });
        }
    }
}