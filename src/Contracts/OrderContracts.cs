namespace CrossApp.Contracts;

// Єдині транспортні контракти між API та Blazor Web.
// Не мають залежностей від Core, Infrastructure або Blazor.
public sealed record SaveOrderLineRequest(
    string? ProductId,
    string? Name,
    decimal Price,
    int Quantity);

public sealed record SaveOrderRequest(
    string? CustomerId,
    DateTime? CreatedAt,
    List<SaveOrderLineRequest?>? Lines);

public sealed record OrderLineResponse(
    string ProductId,
    string Name,
    decimal Price,
    int Quantity);

public sealed record OrderResponse(
    string Id,
    string CustomerId,
    DateTime CreatedAt,
    IReadOnlyList<OrderLineResponse> Lines,
    string Status,
    decimal Total);

public sealed record OrderPageResponse(
    IReadOnlyList<OrderResponse> Items,
    int Total,
    int Page,
    int PageSize);

public sealed record OrderTotalResponse(
    string OrderId,
    decimal Total);
