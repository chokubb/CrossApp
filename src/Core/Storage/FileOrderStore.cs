using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Core.Abstractions;
using Core.Domain;
using Core.Dto;

namespace Core.Storage;

public sealed class FileOrderStore : IOrderStore
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly string _path;

    private readonly Dictionary<string, Order> _orders =
        new(StringComparer.OrdinalIgnoreCase);

    private bool _loaded;

    public FileOrderStore(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        _path = Path.GetFullPath(path);
    }

    // Лабораторна №9: читання всієї колекції.
    public static IReadOnlyList<Order> ImportCollection(
        string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        string fullPath = Path.GetFullPath(path);

        using var stream = File.OpenRead(fullPath);

        List<OrderDto> dtos =
            JsonSerializer.Deserialize<List<OrderDto>>(
                stream, Options)
            ?? throw new JsonException(
                "JSON не містить списку замовлень.");

        var result = new List<Order>(dtos.Count);

        var ids = new HashSet<string>(
            StringComparer.OrdinalIgnoreCase);

        for (int i = 0; i < dtos.Count; i++)
        {
            try
            {
                if (dtos[i] is null)
                {
                    throw new JsonException(
                        $"Запис {i + 1}: порожнє замовлення.");
                }

                Order order = Order.FromDto(dtos[i]);

                if (!ids.Add(order.Id))
                {
                    throw new JsonException(
                        $"Запис {i + 1}: повторюється " +
                        $"ID замовлення {order.Id}.");
                }

                result.Add(order);
            }
            catch (ArgumentException ex)
            {
                throw new JsonException(
                    $"Запис {i + 1}: {ex.Message}", ex);
            }
            catch (DomainException ex)
            {
                throw new JsonException(
                    $"Запис {i + 1}: {ex.Message}", ex);
            }
        }

        return result.AsReadOnly();
    }

    // Лабораторна №9: атомарний запис колекції.
    public static void ExportCollection(
        string path,
        IEnumerable<Order> orders)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        ArgumentNullException.ThrowIfNull(orders);

        string fullPath = Path.GetFullPath(path);

        string directory =
            Path.GetDirectoryName(fullPath)!;

        Directory.CreateDirectory(directory);

        List<OrderDto> dtos = orders
            .OrderBy(order => order.Id, StringComparer.Ordinal)
            .Select(order => order.ToDto())
            .ToList();

        string json = JsonSerializer.Serialize(
            dtos, Options);

        string temporaryPath = Path.Combine(
            directory,
            $".{Path.GetFileName(fullPath)}." +
            $"{Guid.NewGuid():N}.tmp");

        try
        {
            File.WriteAllText(
                temporaryPath,
                json,
                new UTF8Encoding(false));

            File.Move(
                temporaryPath,
                fullPath,
                overwrite: true);
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }

    private void EnsureLoaded()
    {
        if (_loaded)
        {
            return;
        }

        if (File.Exists(_path))
        {
            IReadOnlyList<Order> orders =
                ImportCollection(_path);

            foreach (Order order in orders)
            {
                _orders.Add(order.Id, order);
            }
        }

        _loaded = true;
    }

    private void Save()
    {
        ExportCollection(_path, _orders.Values);
    }

    public IReadOnlyList<Order> List()
    {
        EnsureLoaded();

        return _orders.Values
            .ToList()
            .AsReadOnly();
    }

    public Order? GetById(string id)
    {
        EnsureLoaded();

        return _orders.GetValueOrDefault(id);
    }

    public void Add(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        EnsureLoaded();

        if (_orders.ContainsKey(order.Id))
        {
            throw new InvalidOperationException(
                $"Замовлення з id={order.Id} уже існує.");
        }

        _orders.Add(order.Id, order);

        Save();
    }

    public void Update(Order order)
    {
        ArgumentNullException.ThrowIfNull(order);

        EnsureLoaded();

        if (!_orders.ContainsKey(order.Id))
        {
            throw new InvalidOperationException(
                $"Замовлення з id={order.Id} не знайдено.");
        }

        _orders[order.Id] = order;

        Save();
    }

    public bool Remove(string id)
    {
        EnsureLoaded();

        bool removed = _orders.Remove(id);

        if (removed)
        {
            Save();
        }

        return removed;
    }
}