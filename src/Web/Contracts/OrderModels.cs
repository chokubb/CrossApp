using System.ComponentModel.DataAnnotations;
using CrossApp.Contracts;

namespace Web.Contracts;

// Модель саме для UI. HTTP-DTO залишаються в окремому src/Contracts.
public sealed class OrderFormModel : IValidatableObject
{
    [Required(ErrorMessage = "Укажіть ID клієнта.")]
    [StringLength(80, ErrorMessage = "ID клієнта: максимум 80 символів.")]
    public string CustomerId { get; set; } = "";

    [Required(ErrorMessage = "Укажіть дату замовлення.")]
    public DateTime? CreatedAt { get; set; } = DateTime.Today;

    public List<OrderLineFormModel> Lines { get; set; } = [new()];

    // Локальна перевірка, але бізнес-правила остаточно перевіряє API.
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(CustomerId))
            yield return new ValidationResult("ID клієнта обов'язковий.", [nameof(CustomerId)]);

        if (Lines.Count is < 1 or > 100)
        {
            yield return new ValidationResult(
                "Замовлення повинно містити від 1 до 100 позицій.", [nameof(Lines)]);
        }

        for (int i = 0; i < Lines.Count; i++)
        {
            OrderLineFormModel line = Lines[i];
            if (string.IsNullOrWhiteSpace(line.ProductId))
                yield return new ValidationResult($"Позиція {i + 1}: заповніть ID товару.");
            if (line.ProductId.Length > 80)
                yield return new ValidationResult($"Позиція {i + 1}: ID товару до 80 символів.");
            if (string.IsNullOrWhiteSpace(line.Name))
                yield return new ValidationResult($"Позиція {i + 1}: заповніть назву.");
            if (line.Name.Length > 200)
                yield return new ValidationResult($"Позиція {i + 1}: назва до 200 символів.");
            if (line.Price <= 0)
                yield return new ValidationResult($"Позиція {i + 1}: ціна має бути більшою за нуль.");
            if (line.Quantity <= 0)
                yield return new ValidationResult($"Позиція {i + 1}: кількість має бути більшою за нуль.");
        }
        // Перевірка дублікатів ID тут навмисно НЕ дублюється:
        // API покаже 400 із помилкою для конкретної товарної позиції.
    }

    public SaveOrderRequest ToRequest()
    {
        DateTime? date = CreatedAt.HasValue
            ? DateTime.SpecifyKind(CreatedAt.Value, DateTimeKind.Utc)
            : null;

        return new SaveOrderRequest(
            CustomerId.Trim(),
            date,
            Lines.Select(l => (SaveOrderLineRequest?)new SaveOrderLineRequest(
                l.ProductId.Trim(), l.Name.Trim(), l.Price, l.Quantity)).ToList());
    }

    public static OrderFormModel FromOrder(OrderResponse order) => new()
    {
        CustomerId = order.CustomerId,
        CreatedAt = order.CreatedAt.Date,
        Lines = order.Lines.Select(l => new OrderLineFormModel
        {
            ProductId = l.ProductId,
            Name = l.Name,
            Price = l.Price,
            Quantity = l.Quantity
        }).ToList()
    };
}

public sealed class OrderLineFormModel
{
    public string ProductId { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; } = 1;
}

public sealed record ApiResult(
    bool Ok,
    string? Message = null,
    Dictionary<string, string[]>? Errors = null);

public sealed class ApiProblem
{
    public string? Title { get; set; }
    public string? Detail { get; set; }
    public Dictionary<string, string[]>? Errors { get; set; }
}
