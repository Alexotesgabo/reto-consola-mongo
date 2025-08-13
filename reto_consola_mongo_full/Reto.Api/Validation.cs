using FluentValidation;
using Reto.Shared.DTOs;

namespace Reto.Api.Validation;

public class RegisterRequestValidator : AbstractValidator<RegisterRequest>
{
    public RegisterRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(200);
        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .Matches("[a-z]").WithMessage("Debe incluir minúsculas")
            .Matches("[A-Z]").WithMessage("Debe incluir mayúsculas")
            .Matches("[0-9]").WithMessage("Debe incluir números")
            .Matches("[!@#$%^&*(),.?\":{}|<>]").WithMessage("Debe incluir un carácter especial");
    }
}

public class LoginRequestValidator : AbstractValidator<LoginRequest>
{
    public LoginRequestValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}

public class UpdatePasswordRequestValidator : AbstractValidator<UpdatePasswordRequest>
{
    public UpdatePasswordRequestValidator()
    {
        RuleFor(x => x.CurrentPassword).NotEmpty();
        RuleFor(x => x.NewPassword)
            .NotEmpty()
            .MinimumLength(8)
            .Matches("[a-z]").WithMessage("Debe incluir minúsculas")
            .Matches("[A-Z]").WithMessage("Debe incluir mayúsculas")
            .Matches("[0-9]").WithMessage("Debe incluir números")
            .Matches("[!@#$%^&*(),.?\":{}|<>]").WithMessage("Debe incluir un carácter especial");
    }
}

public class ProductDtoValidator : AbstractValidator<ProductDto>
{
    public ProductDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Stock).GreaterThanOrEqualTo(0);
    }
}
