using System.Collections.Concurrent;
using SkyRoute.Application.Abstractions;
using SkyRoute.Domain.Bookings;

namespace SkyRoute.Infrastructure.Persistence;

public sealed class InMemoryBookingRepository : IBookingRepository
{
    private readonly ConcurrentDictionary<string, Booking> _bookings = new(StringComparer.Ordinal);

    public bool TryAdd(Booking booking)
    {
        ArgumentNullException.ThrowIfNull(booking);
        return _bookings.TryAdd(booking.Reference.Value, booking);
    }

    public Booking? Find(string reference)
    {
        if (string.IsNullOrWhiteSpace(reference))
            return null;

        return _bookings.TryGetValue(reference.Trim(), out var booking) ? booking : null;
    }
}
