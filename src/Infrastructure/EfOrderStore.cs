using Core.Abstractions;
using Core.Domain;
using Core.Dto;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfOrderStore(AppDbContext db)
    : IAsyncOrderStore
{
    private static Order ToDomain(OrderRow row)
    {
        var lines = row.Lines
            .OrderBy(line => line.Id)
            .Select(line => new OrderLineDto(
                line.ProductId,
                line.Name,
                line.Price,
                line.Quantity))
            .ToArray();

        var dto = new OrderDto(
            row.Id,
            row.CustomerId,
            row.CreatedAt,
            lines,
            row.Status);

        return Order.FromDto(dto);
    }

    private static OrderLineRow ToLineRow(
        OrderLine line,
        string orderId)
    {
        return new OrderLineRow
        {
            OrderId = orderId,
            ProductId = line.ProductId,
            Name = line.Name,
            Price = line.Price,
            Quantity = line.Quantity
        };
    }

    private static OrderRow ToRow(Order order)
    {
        return new OrderRow
        {
            Id = order.Id,
            CustomerId = order.CustomerId,
            CreatedAt = order.CreatedAt,
            Status = order.Status.ToString(),
            Lines = order.Lines
                .Select(line => ToLineRow(line, order.Id))
                .ToList()
        };
    }

    public async Task<IReadOnlyList<Order>> ListAsync(
        CancellationToken ct = default)
    {
        var rows = await db.Orders
            .AsNoTracking()
            .Include(order => order.Lines)
            .OrderBy(order => order.CreatedAt)
            .ThenBy(order => order.Id)
            .ToListAsync(ct);

        return rows.Select(ToDomain).ToList();
    }

    public async Task<Order?> GetByIdAsync(
        string id,
        CancellationToken ct = default)
    {
        var row = await db.Orders
            .AsNoTracking()
            .Include(order => order.Lines)
            .SingleOrDefaultAsync(
                order => order.Id == id, ct);

        return row is null ? null : ToDomain(row);
    }

    public async Task AddAsync(
        Order order,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        db.Orders.Add(ToRow(order));
        await db.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(
        Order order,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        var row = await db.Orders
            .Include(x => x.Lines)
            .SingleOrDefaultAsync(
                x => x.Id == order.Id, ct);

        if (row is null)
        {
            throw new InvalidOperationException(
                $"Замовлення {order.Id} не знайдено.");
        }

        row.CustomerId = order.CustomerId;
        row.CreatedAt = order.CreatedAt;
        row.Status = order.Status.ToString();

        db.OrderLines.RemoveRange(row.Lines);
        row.Lines.Clear();

        foreach (var line in order.Lines)
        {
            row.Lines.Add(ToLineRow(line, order.Id));
        }

        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> RemoveAsync(
        string id,
        CancellationToken ct = default)
    {
        var row = await db.Orders
            .SingleOrDefaultAsync(x => x.Id == id, ct);

        if (row is null)
            return false;

        db.Orders.Remove(row);
        await db.SaveChangesAsync(ct);

        return true;
    }
}