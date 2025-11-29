using RealtimeWebhooks.Domain.Entities;
using RealtimeWebhooks.Infrastructure.Data;
using RealtimeWebhooks.Shared.DTOs;

namespace RealtimeWebhooks.Application.Services;

public interface IBookingService
{
    Task<Booking> CreateBookingAsync(CreateBookingRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Booking>> GetAllBookingsAsync(CancellationToken cancellationToken = default);
    Task<Booking?> GetBookingByIdAsync(Guid id, CancellationToken cancellationToken = default);
}

public class BookingService : IBookingService
{
    private readonly IBookingRepository _bookingRepository;

    public BookingService(IBookingRepository bookingRepository)
    {
        _bookingRepository = bookingRepository;
    }

    public async Task<Booking> CreateBookingAsync(CreateBookingRequest request, CancellationToken cancellationToken = default)
    {
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            CustomerEmail = request.CustomerEmail,
            Start = request.Start,
            End = request.End,
            Status = "Pending"
        };

        await _bookingRepository.AddAsync(booking, cancellationToken);
        await _bookingRepository.SaveChangesAsync(cancellationToken);

        return booking;
    }

    public async Task<IReadOnlyList<Booking>> GetAllBookingsAsync(CancellationToken cancellationToken = default)
    {
        return await _bookingRepository.GetAllAsync(cancellationToken);
    }

    public async Task<Booking?> GetBookingByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await _bookingRepository.GetByIdAsync(id, cancellationToken);
    }
}