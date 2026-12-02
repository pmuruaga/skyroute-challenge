using FluentValidation.TestHelper;
using SkyRoute.Application.Validation;
using SkyRoute.Domain.Common;

namespace SkyRoute.UnitTests.Bookings;

public class DocumentNumberValidatorTests
{
    private readonly DocumentNumberValidator _validator = new();

    [Theory]
    [InlineData("12345678")]
    [InlineData("1234567")]
    public void National_id_accepts_seven_or_eight_digits(string number)
    {
        var result = _validator.TestValidate(new DocumentCheck(DocumentType.NationalId, number));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("123456")]
    [InlineData("123456789")]
    [InlineData("AB123456")]
    [InlineData("")]
    public void National_id_rejects_anything_else(string number)
    {
        var result = _validator.TestValidate(new DocumentCheck(DocumentType.NationalId, number));

        result.ShouldHaveValidationErrorFor("passenger.documentNumber");
    }

    [Theory]
    [InlineData("AAB123456")]
    [InlineData("ab1234")]
    [InlineData("123456789")]
    public void Passport_accepts_six_to_nine_letters_or_digits_after_normalization(string number)
    {
        var result = _validator.TestValidate(new DocumentCheck(DocumentType.Passport, number));

        result.ShouldNotHaveAnyValidationErrors();
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("ABC-1234")]
    [InlineData("AAB1234567")]
    public void Passport_rejects_anything_else(string number)
    {
        var result = _validator.TestValidate(new DocumentCheck(DocumentType.Passport, number));

        result.ShouldHaveValidationErrorFor("passenger.documentNumber");
    }
}
