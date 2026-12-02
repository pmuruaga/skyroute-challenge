using FluentValidation;
using SkyRoute.Application.Bookings;

namespace SkyRoute.Application.Validation;

public sealed class CreateBookingRequestValidator : AbstractValidator<CreateBookingRequest>
{
    public CreateBookingRequestValidator()
    {
        RuleFor(request => request.OfferId)
            .NotEmpty()
            .WithMessage("Offer id is required.");

        RuleFor(request => request.Passenger)
            .NotNull()
            .WithMessage("Passenger is required.");

        When(request => request.Passenger is not null, () =>
        {
            RuleFor(request => request.Passenger.FullName)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("Full name is required.")
                .Length(2, 100)
                .WithMessage("Full name must be between 2 and 100 characters.")
                .Must(HasTwoWords)
                .WithMessage("Full name must include a first and last name.");

            RuleFor(request => request.Passenger.Email)
                .Cascade(CascadeMode.Stop)
                .NotEmpty()
                .WithMessage("Email is required.")
                .EmailAddress()
                .WithMessage("Email is not valid.");

            RuleFor(request => request.Passenger.DocumentNumber)
                .NotEmpty()
                .WithMessage("Document number is required.");
        });
    }

    private static bool HasTwoWords(string name) =>
        name.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length >= 2;
}
