using SkyRoute.Domain.Bookings;

namespace SkyRoute.Application.Abstractions;

public interface IBookingRepository
{
    bool TryAdd(Booking booking);

    Booking? Find(string reference);
}
