using FluentValidation;
using SkyRoute.Application.Abstractions;
using SkyRoute.Application.Flights;

namespace SkyRoute.Application.Validation;

public sealed class SearchFlightsRequestValidator : AbstractValidator<SearchFlightsRequest>
{
    public SearchFlightsRequestValidator(IAirportCatalog airports, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(airports);
        ArgumentNullException.ThrowIfNull(time);

        RuleFor(request => request.Origin)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Origin is required.")
            .Must(code => airports.FindByCode(code) is not null)
            .WithMessage("Origin airport does not exist.");

        RuleFor(request => request.Destination)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithMessage("Destination is required.")
            .Must(code => airports.FindByCode(code) is not null)
            .WithMessage("Destination airport does not exist.");

        RuleFor(request => request.Destination)
            .Must((request, destination) =>
                string.IsNullOrWhiteSpace(request.Origin)
                || string.IsNullOrWhiteSpace(destination)
                || !string.Equals(request.Origin.Trim(), destination.Trim(), StringComparison.OrdinalIgnoreCase))
            .WithMessage("Origin and destination must be different.");

        RuleFor(request => request.DepartureDate)
            .Must(date => date >= DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime).AddDays(-1))
            .WithMessage("Departure date cannot be earlier than yesterday (UTC).");

        RuleFor(request => request.Passengers)
            .InclusiveBetween(1, 9)
            .WithMessage("Passengers must be between 1 and 9.");

        RuleFor(request => request.Cabin)
            .IsInEnum()
            .WithMessage("Cabin is not valid.");
    }
}
