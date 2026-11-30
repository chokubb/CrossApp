using Core.Abstractions;
using Core.Domain;

namespace Core.Storage;

public sealed class InMemoryOrderStore :
    IOrderStore,
    IAsyncOrderStore
{
    private readonly object _sync = new();

    private readonly Dictionary<string, Order> _orders;

    public InMemoryOrderStore(
        IEnumerable<Order>? seed = null)
    {
        _orders = (seed ?? [])
            .ToDictionary(
                order => order.Id,
                StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<Order> List()
    {
        lock (_sync)
        {
            return _orders.Values
                .ToList()
                .AsReadOnly();
        }
    }

    public Order? GetById(string id)
    {
        lock (_sync)
        {
            return _orders.GetValueOrDefault(id);
        }
    }

    public void Add(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        lock (_sync)
        {
            if (_orders.ContainsKey(order.Id))
            {
                throw new InvalidOperationException(
                    $"Замовлення {order.Id} уже існує.");
            }

            _orders.Add(order.Id, order);
        }
    }

    public void Update(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        lock (_sync)
        {
            if (!_orders.ContainsKey(order.Id))
            {
                throw new InvalidOperationException(
                    $"Замовлення {order.Id} не знайдено.");
            }

            _orders[order.Id] = order;
        }
    }

    public bool Remove(string id)
    {
        lock (_sync)
        {
            return _orders.Remove(id);
        }
    }

    public Task<IReadOnlyList<Order>> ListAsync(
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(List());
    }

    public Task<Order?> GetByIdAsync(
        string id,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(GetById(id));
    }

    public Task AddAsync(
        Order order,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        Add(order);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(
        Order order,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        Update(order);
        return Task.CompletedTask;
    }

    public Task<bool> RemoveAsync(
        string id,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();
        return Task.FromResult(Remove(id));
    }
}