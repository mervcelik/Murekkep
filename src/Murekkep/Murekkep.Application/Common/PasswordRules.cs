using FluentValidation;

namespace Murekkep.Application.Common;

/// <summary>Şifre politikası (02-MIMARI.md §3): en az 8 karakter, en az bir harf ve bir rakam.</summary>
public static class PasswordRules
{
    public const int MinLength = 8;
    public const int MaxLength = 128;

    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> rule) =>
        rule
            .NotEmpty().WithMessage("Şifre boş olamaz.")
            .MinimumLength(MinLength).WithMessage($"Şifre en az {MinLength} karakter olmalı.")
            .MaximumLength(MaxLength).WithMessage($"Şifre en fazla {MaxLength} karakter olabilir.")
            .Must(p => p is not null && p.Any(char.IsLetter)).WithMessage("Şifre en az bir harf içermeli.")
            .Must(p => p is not null && p.Any(char.IsDigit)).WithMessage("Şifre en az bir rakam içermeli.");
}
