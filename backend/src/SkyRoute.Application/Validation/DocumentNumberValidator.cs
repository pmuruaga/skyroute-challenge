using FluentValidation;
using SkyRoute.Domain.Common;

namespace SkyRoute.Application.Validation;

public sealed record DocumentCheck(DocumentType Type, string Number);

public sealed class DocumentNumberValidator : AbstractValidator<DocumentCheck>
{
    public DocumentNumberValidator()
    {
        RuleFor(check => check.Number)
            .Must((check, number) => DocumentRules.IsValid(check.Type, number))
            .WithMessage(check => DocumentRules.Message(check.Type))
            .OverridePropertyName("passenger.documentNumber");
    }
}
