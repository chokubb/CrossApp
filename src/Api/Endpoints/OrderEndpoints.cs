using Api.Contracts;
using Api.Validation;
using Core.Abstractions;
using Core.Domain;
using CrossApp.Contracts;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Api.Endpoints;

public static class OrderEndpoints
{
    public static void MapOrders(this WebApplication app)
    {
        var group = app.MapGroup("/api/orders")
            .WithTags("Orders");

        group.MapGet("", GetOrders)
            .WithName("GetOrders");

        group.MapGet("/{id}", GetOrderById)
            .WithName("GetOrderById");

        group.MapGet("/{id}/total", GetOrderTotal)
            .WithName("GetOrderTotal");

        group.MapPost("", CreateOrder)
            .WithName("CreateOrder")
            .AddEndpointFilter<OrderValidationFilter>()
            .ProducesValidationProblem();

        group.MapPut("/{id}", ReplaceOrder)
            .WithName("ReplaceOrder")
            .AddEndpointFilter<OrderValidationFilter>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id}", DeleteOrder)
            .WithName("DeleteOrder");
    }

    // Пошук та сортування відбуваються на боці API, а не у Blazor.
    private static async Task<Results<Ok<OrderPageResponse>, ValidationProblem>>
        GetOrders(
            IAsyncOrderStore store,
            CancellationToken ct,
            int page = 1,
            int pageSize = 20,
            string? search = null,
            string sort = "newest")
    {
        var errors = new Dictionary<string, string[]>();

        if (page < 1)
            errors["page"] = ["Номер сторінки має бути від 1."];
        if (pageSize < 1 || pageSize > 100)
            errors["pageSize"] = ["Розмір сторінки: від 1 до 100."];
        if (sort is not ("newest" or "oldest" or "total_desc" or "total_asc" or "customer"))
            errors["sort"] = ["Доступні значення: newest, oldest, total_desc, total_asc, customer."];

        if (errors.Count > 0)
            return TypedResults.ValidationProblem(errors);

        IReadOnlyList<Order> orders = await store.ListAsync(ct);
        IEnumerable<Order> query = orders;

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(order =>
                order.Id.Contains(search, StringComparison.OrdinalIgnoreCase)
                || order.CustomerId.Contains(search, StringComparison.OrdinalIgnoreCase)
                || order.Lines.Any(line => line.Name.Contains(
                    search, StringComparison.OrdinalIgnoreCase)));
        }

        IOrderedEnumerable<Order> sorted = sort switch
        {
            "oldest" => query.OrderBy(o => o.CreatedAt).ThenBy(o => o.Id),
            "total_desc" => query.OrderByDescending(o => o.Total).ThenBy(o => o.Id),
            "total_asc" => query.OrderBy(o => o.Total).ThenBy(o => o.Id),
            "customer" => query.OrderBy(o => o.CustomerId).ThenBy(o => o.Id),
            _ => query.OrderByDescending(o => o.CreatedAt).ThenBy(o => o.Id)
        };

        List<Order> filtered = sorted.ToList();
        int offset = (int)Math.Min((long)(page - 1) * pageSize, int.MaxValue);

        var items = filtered.Skip(offset).Take(pageSize)
            .Select(o => o.ToResponse()).ToList();

        return TypedResults.Ok(new OrderPageResponse(
            items, filtered.Count, page, pageSize));
    }

    private static async Task<Results<Ok<OrderResponse>, NotFound>>
        GetOrderById(string id, IAsyncOrderStore store, CancellationToken ct)
    {
        Order? order = await store.GetByIdAsync(id, ct);
        return order is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(order.ToResponse());
    }

    private static async Task<Results<Ok<OrderTotalResponse>, NotFound>>
        GetOrderTotal(string id, IAsyncOrderStore store, CancellationToken ct)
    {
        Order? order = await store.GetByIdAsync(id, ct);
        return order is null
            ? TypedResults.NotFound()
            : TypedResults.Ok(new OrderTotalResponse(order.Id, order.Total));
    }

    private static async Task<Created<OrderResponse>>
        CreateOrder(SaveOrderRequest request, IAsyncOrderStore store, CancellationToken ct)
    {
        Order order = BuildOrder(request);
        await store.AddAsync(order, ct);
        return TypedResults.Created($"/api/orders/{order.Id}", order.ToResponse());
    }

    private static async Task<Results<Ok<OrderResponse>, NotFound>>
        ReplaceOrder(
            string id,
            SaveOrderRequest request,
            IAsyncOrderStore store,
            CancellationToken ct)
    {
        Order? existing = await store.GetByIdAsync(id, ct);
        if (existing is null)
            return TypedResults.NotFound();

        if (existing.Status != OrderStatus.Draft)
        {
            throw new DomainException(
                $"Замовлення {id} має стан {existing.Status}. " +
                "Змінювати можна лише чернетку.");
        }

        Order replacement = BuildOrder(request, id);
        await store.UpdateAsync(replacement, ct);
        return TypedResults.Ok(replacement.ToResponse());
    }

    private static async Task<Results<NoContent, NotFound>>
        DeleteOrder(string id, IAsyncOrderStore store, CancellationToken ct)
    {
        bool removed = await store.RemoveAsync(id, ct);
        return removed ? TypedResults.NoContent() : TypedResults.NotFound();
    }

    private static Order BuildOrder(SaveOrderRequest request, string? id = null)
    {
        Order order = Order.Create(
            request.CustomerId!, id, request.CreatedAt!.Value);

        foreach (SaveOrderLineRequest? line in request.Lines!)
        {
            order.AddLine(
                line!.ProductId!, line.Name!, line.Price, line.Quantity);
        }

        return order;
    }
}
