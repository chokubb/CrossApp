using Core.Domain;
using Core.Dto;

namespace Api.Contracts;

// Дані, які клієнт надсилає для створення
// або повного оновлення замовлення.
public sealed record SaveOrderRequest(
    string? CustomerId,
    DateTime? CreatedAt,
    List<SaveOrderLineRequest?>? Lines);

// Одна товарна позиція у вхідному запиті.
public sealed record SaveOrderLineRequest(
    string? ProductId,
    string? Name,
    decimal Price,
    int Quantity);

// Дані, які API повертає клієнту.
public sealed record OrderResponse(
    string Id,
    string CustomerId,
    DateTime CreatedAt,
    IReadOnlyList<OrderLineDto> Lines,
    string Status,
    decimal Total)
{
    public static OrderResponse FromDomain(Order order)
    {
        return new OrderResponse(
            order.Id,
            order.CustomerId,
            order.CreatedAt,
            order.Lines.Select(line => line.ToDto()).ToArray(),
            order.Status.ToString(),
            order.Total);
    }
}

// Відповідь для пагінації.
public sealed record OrderPageResponse(
    IReadOnlyList<OrderResponse> Items,
    int Total,
    int Page,
    int PageSize);

// Відповідь для суми одного замовлення.
public sealed record OrderTotalResponse(
    string OrderId,
    decimal Total);