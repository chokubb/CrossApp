using Core.Domain;
using CrossApp.Contracts;

namespace Api.Contracts;

// Перетворення доменної сутності на публічний HTTP-контракт.
// Контракти лежать у src/Contracts, а знання про Core залишаються в Api.
internal static class OrderMappings
{
    public static OrderResponse ToResponse(this Order order)
    {
        return new OrderResponse(
            order.Id,
            order.CustomerId,
            order.CreatedAt,
            order.Lines.Select(line => new OrderLineResponse(
                line.ProductId,
                line.Name,
                line.Price,
                line.Quantity)).ToArray(),
            order.Status.ToString(),
            order.Total);
    }
}
