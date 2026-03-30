using System.ComponentModel.DataAnnotations;
using CommerceHub.API.DTOs;
using FluentAssertions;

namespace CommerceHub.Tests.Validation;

[TestFixture]
public class CheckoutDtoValidationTests
{
    private const string ValidObjectId = "64ab1234567890abcdef1234";

    [Test]
    public void CheckoutItemDto_QuantityZero_FailsValidation()
    {
        var dto = new CheckoutItemDto { ProductId = ValidObjectId, Quantity = 0 };
        var results = new List<ValidationResult>();

        var valid = Validator.TryValidateObject(
            dto,
            new ValidationContext(dto),
            results,
            validateAllProperties: true);

        valid.Should().BeFalse();
        results.Should().Contain(r => r.MemberNames.Contains(nameof(CheckoutItemDto.Quantity)));
    }

    [Test]
    public void CheckoutItemDto_QuantityNegative_FailsValidation()
    {
        var dto = new CheckoutItemDto { ProductId = ValidObjectId, Quantity = -1 };
        var results = new List<ValidationResult>();

        var valid = Validator.TryValidateObject(
            dto,
            new ValidationContext(dto),
            results,
            validateAllProperties: true);

        valid.Should().BeFalse();
        results.Should().Contain(r => r.MemberNames.Contains(nameof(CheckoutItemDto.Quantity)));
    }

    [Test]
    public void CheckoutRequest_EmptyItems_FailsValidation()
    {
        var request = new CheckoutRequest { Items = [] };
        var results = new List<ValidationResult>();

        var valid = Validator.TryValidateObject(
            request,
            new ValidationContext(request),
            results,
            validateAllProperties: true);

        valid.Should().BeFalse();
        results.Should().Contain(r => r.MemberNames.Contains(nameof(CheckoutRequest.Items)));
    }
}
