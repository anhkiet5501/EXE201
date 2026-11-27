using FluentValidation;
using Mimo.Application.DTOs.Auth;

namespace Mimo.Application.Validators.Auth
{
    public class GoogleAuthRequestValidator : AbstractValidator<GoogleAuthRequestDto>
    {
        public GoogleAuthRequestValidator()
        {
            RuleFor(x => x.IdToken)
                .NotEmpty().WithMessage("Google ID Token không được để trống.")
                .MaximumLength(4096).WithMessage("Google ID Token không hợp lệ.");
        }
    }
}
