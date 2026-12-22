using Core.Application.Requests;
using FluentValidation;

namespace Murekkep.Application.Features.Reports.Queries;

internal static class ReportValidation
{
    public static void Paging<T>(AbstractValidator<T> v, Func<T, int> page, Func<T, int> pageSize)
    {
        v.RuleFor(x => page(x)).GreaterThanOrEqualTo(1).OverridePropertyName("Page");
        v.RuleFor(x => pageSize(x)).InclusiveBetween(1, PageRequest.MaxPageSize).OverridePropertyName("PageSize");
    }

    public static IRuleBuilderOptions<T, DateOnly> NotBefore<T>(this IRuleBuilder<T, DateOnly> rule, Func<T, DateOnly> from) =>
        rule.Must((x, to) => to >= from(x)).WithMessage("Bitiş tarihi başlangıçtan önce olamaz.");
}
