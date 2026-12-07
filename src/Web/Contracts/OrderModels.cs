namespace Web.Contracts;

public sealed class OrderModel
{
    public string Id { get; set; } = "";
    public string CustomerId { get; set; } = "";
    public DateTime CreatedAt { get; set; }

    public List<OrderLineModel> Lines { get; set; } = [];

    public string Status { get; set; } = "";
    public decimal Total { get; set; }
}

public sealed class OrderLineModel
{
    public string ProductId { get; set; } = "";
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}

public sealed class OrderPageModel
{
    public List<OrderModel> Items { get; set; } = [];
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
}