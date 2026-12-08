using Core.Application.Pipelines.Validation;
using FluentValidation;
using MediatR;
using ValidationException = Core.CrossCuttingConcerns.Exceptions.ValidationException;

namespace Core.UnitTests.Application;

public sealed class ValidationBehaviorTests
{
    public sealed record Line(decimal Quantity);

    public sealed record CreateThing(string Name, string TaxNumber, IReadOnlyList<Line> Lines) : IRequest<string>;

    private sealed class CreateThingValidator : AbstractValidator<CreateThing>
    {
        public CreateThingValidator()
        {
            RuleFor(x => x.Name).NotEmpty().WithMessage("Ünvan zorunludur.");
            RuleFor(x => x.TaxNumber).Length(10, 11).WithMessage("Vergi no 10 veya 11 hane olmalıdır.");
            RuleForEach(x => x.Lines).ChildRules(line =>
                line.RuleFor(l => l.Quantity).GreaterThan(0).WithMessage("Miktar sıfırdan büyük olmalıdır."));
        }
    }

    private sealed class SecondValidator : AbstractValidator<CreateThing>
    {
        public SecondValidator() =>
            RuleFor(x => x.Name).MaximumLength(3).WithMessage("Ünvan en fazla 3 karakter.");
    }

    private static readonly RequestHandlerDelegate<string> Handler = _ => Task.FromResult("tamam");

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Gecersiz_istekte_handler_cagrilmadan_alan_bazli_ValidationException_firlatir()
    {
        var handlerCalled = false;
        var behavior = new ValidationBehavior<CreateThing, string>([new CreateThingValidator()]);
        var request = new CreateThing("", "123", [new Line(1), new Line(0)]);

        var act = () => behavior.Handle(request, _ =>
        {
            handlerCalled = true;
            return Task.FromResult("tamam");
        }, Ct);

        var exception = (await act.Should().ThrowAsync<ValidationException>()).Which;
        handlerCalled.Should().BeFalse();
        exception.ErrorCode.Should().Be("VALIDATION_FAILED");
        exception.Errors.Should().BeEquivalentTo(new Dictionary<string, string[]>
        {
            ["name"] = ["Ünvan zorunludur."],
            ["taxNumber"] = ["Vergi no 10 veya 11 hane olmalıdır."],
            ["lines[1].quantity"] = ["Miktar sıfırdan büyük olmalıdır."],
        });
    }

    [Fact]
    public async Task Birden_fazla_dogrulayicinin_hatalari_birlestirilir()
    {
        var behavior = new ValidationBehavior<CreateThing, string>([new CreateThingValidator(), new SecondValidator()]);

        var act = () => behavior.Handle(new CreateThing("Uzun Ünvan", "1234567890", []), Handler, Ct);

        var exception = (await act.Should().ThrowAsync<ValidationException>()).Which;
        exception.Errors.Should().ContainKey("name").WhoseValue.Should().Equal("Ünvan en fazla 3 karakter.");
    }

    [Fact]
    public async Task Gecerli_istekte_handler_sonucunu_doner()
    {
        var behavior = new ValidationBehavior<CreateThing, string>([new CreateThingValidator()]);

        var result = await behavior.Handle(new CreateThing("ABC", "1234567890", [new Line(2)]), Handler, Ct);

        result.Should().Be("tamam");
    }

    [Fact]
    public async Task Dogrulayici_yoksa_dogrudan_devam_eder()
    {
        var behavior = new ValidationBehavior<CreateThing, string>([]);

        var result = await behavior.Handle(new CreateThing("", "", []), Handler, Ct);

        result.Should().Be("tamam");
    }
}
