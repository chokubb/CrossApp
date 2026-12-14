using CrossApp.Contracts;
using FluentValidation;

namespace Api.Validation;

public sealed class SaveOrderValidator :
    AbstractValidator<SaveOrderRequest>
{
    public SaveOrderValidator()
    {
        RuleFor(x => x.CustomerId)
            .NotEmpty()
            .WithMessage("ID клієнта обов'язковий.")
            .MaximumLength(80)
            .WithMessage("ID клієнта: максимум 80 символів.");

        RuleFor(x => x.CreatedAt)
            .Must(date => date.HasValue &&
                          date.Value != default)
            .WithMessage("Потрібна дата створення.");

        RuleFor(x => x.Lines)
            .Must(lines => lines is { Count: > 0 and <= 100 })
            .WithMessage(
                "Замовлення повинно містити від 1 до 100 позицій.");

        RuleFor(x => x.Lines)
            .Custom((lines, context) =>
            {
                if (lines is null)
                    return;

                var ids = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);

                for (int i = 0; i < lines.Count; i++)
                {
                    SaveOrderLineRequest? line = lines[i];

                    if (line is null)
                    {
                        context.AddFailure(
                            $"Lines[{i}]",
                            "Позиція не може бути порожньою.");
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(line.ProductId) ||
                        line.ProductId.Length > 80)
                    {
                        context.AddFailure(
                            $"Lines[{i}].ProductId",
                            "ID товару обов'язковий, до 80 символів.");
                    }
                    else if (!ids.Add(line.ProductId.Trim()))
                    {
                        context.AddFailure(
                            $"Lines[{i}].ProductId",
                            "Товар із таким ID уже є в замовленні.");
                    }

                    if (string.IsNullOrWhiteSpace(line.Name) ||
                        line.Name.Length > 200)
                    {
                        context.AddFailure(
                            $"Lines[{i}].Name",
                            "Назва обов'язкова, до 200 символів.");
                    }

                    if (line.Price <= 0)
                    {
                        context.AddFailure(
                            $"Lines[{i}].Price",
                            "Ціна має бути більшою за нуль.");
                    }

                    if (line.Quantity <= 0)
                    {
                        context.AddFailure(
                            $"Lines[{i}].Quantity",
                            "Кількість має бути більшою за нуль.");
                    }
                }
            });
    }
}

public sealed class OrderValidationFilter(
    IValidator<SaveOrderRequest> validator)
    : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        SaveOrderRequest? request = context.Arguments
            .OfType<SaveOrderRequest>()
            .FirstOrDefault();

        if (request is null)
        {
            return await next(context);
        }

        var result = await validator.ValidateAsync(
            request,
            context.HttpContext.RequestAborted);

        if (!result.IsValid)
        {
            Dictionary<string, string[]> errors =
                result.Errors
                    .GroupBy(error => error.PropertyName)
                    .ToDictionary(
                        group => group.Key,
                        group => group
                            .Select(error => error.ErrorMessage)
                            .Distinct()
                            .ToArray());

            return TypedResults.ValidationProblem(errors);
        }

        return await next(context);
    }
}