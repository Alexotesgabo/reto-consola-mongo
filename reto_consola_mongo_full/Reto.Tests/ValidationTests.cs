using FluentAssertions;
using Reto.Api.Validation;
using Reto.Shared.DTOs;

namespace Reto.Tests;

public class ValidationTests
{
    [Fact]
    public void Register_InvalidPassword_ShouldFail()
    {
        var v = new RegisterRequestValidator();
        var result = v.Validate(new RegisterRequest("user@test.com", "abc"));
        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void Product_NegativePrice_ShouldFail()
    {
        var v = new ProductDtoValidator();
        var result = v.Validate(new ProductDto(null, "Test", -1, 0));
        result.IsValid.Should().BeFalse();
    }
}
