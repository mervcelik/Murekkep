using FluentValidation;
using Murekkep.Domain.ValueObjects;

namespace Murekkep.Application.Common;

public static class CommonRules
{
    public const int EmailMaxLength = 256;

    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilder<T, string> rule) =>
        rule
            .NotEmpty().WithMessage("E-posta boş olamaz.")
            .MaximumLength(EmailMaxLength).WithMessage($"E-posta en fazla {EmailMaxLength} karakter olabilir.")
            .EmailAddress().WithMessage("Geçerli bir e-posta adresi girin.");

    public static IRuleBuilderOptions<T, string?> ValidTaxNumber<T>(this IRuleBuilder<T, string?> rule) =>
        rule
            .NotEmpty().WithMessage("Vergi No / TCKN boş olamaz.")
            .Must(TaxNumber.IsValid).WithMessage("Geçerli bir Vergi No (10 hane) veya TCKN (11 hane) girin.");
}
