using SkyRoute.Domain.Common;

namespace SkyRoute.Domain.Bookings;

public sealed record Passenger(string FullName, string Email, DocumentType DocumentType, string DocumentNumber);
