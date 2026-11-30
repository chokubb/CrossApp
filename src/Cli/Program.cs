using System.Reflection;
using System.Text.Json;
using Core.Abstractions;
using Core.Configuration;
using Core.Domain;
using Core.Services;
using Core.Storage;
using Microsoft.Extensions.Configuration;

string command = args.FirstOrDefault(
    arg => !arg.StartsWith("--")) ?? "import";

string environmentName =
    Environment.GetEnvironmentVariable(
        "CROSSAPP_ENVIRONMENT") ?? "Development";

// У конфігурацію передаємо тільки аргументи ключ=значення.
// --file та --cache залишаються прапорцями StoreFactory.
string[] configurationArgs = args
    .Where(arg =>
        arg.StartsWith("--") &&
        arg.Contains('='))
    .ToArray();

IConfiguration configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile(
        "appsettings.json",
        optional: false)
    .AddJsonFile(
        $"appsettings.{environmentName}.json",
        optional: true)
    .AddUserSecrets(
        Assembly.GetExecutingAssembly(),
        optional: true)
    .AddEnvironmentVariables(prefix: "CROSSAPP_")
    .AddCommandLine(configurationArgs)
    .Build();

AppOptions options =
    configuration.Get<AppOptions>() ?? new AppOptions();

// Спеціальна проста змінна з методички.
string? legacyPath =
    Environment.GetEnvironmentVariable(
        "CROSSAPP_DATA_PATH");

if (!string.IsNullOrWhiteSpace(legacyPath))
{
    options.Storage.DataPath = legacyPath;
}

try
{
    string dataFilePath =
        options.Storage.ResolveFullPath(
            AppContext.BaseDirectory);

    string? apiKey =
        configuration["Integration:ApiKey"];

    Console.WriteLine("=== CrossApp: лабораторна №9 ===");
    Console.WriteLine(
        $"Профіль: {environmentName}");
    Console.WriteLine(
        $"Рівень логування: {options.Logging.MinimumLevel}");
    Console.WriteLine(
        $"Валюта: {options.Orders.Currency}");
    Console.WriteLine(
        $"Файл даних: {dataFilePath}");

    Console.WriteLine(
        string.IsNullOrWhiteSpace(apiKey)
            ? "ApiKey: не заданий"
            : $"ApiKey: присутній, довжина {apiKey.Length}");

    Console.WriteLine();

    IOrderStore store =
        StoreFactory.Create(args, dataFilePath);

    OrderService service = new OrderService(store);

    if (command == "export")
    {
        IReadOnlyList<Order> orders = service.All();

        FileOrderStore.ExportCollection(
            dataFilePath,
            orders);

        Console.WriteLine(
            $"Експортовано {orders.Count} замовлень.");

        Console.WriteLine(
            $"Сума замовлень: " +
            $"{orders.Sum(order => order.Total):F2} " +
            options.Orders.Currency);

        return 0;
    }

    if (command == "import-all")
    {
        IReadOnlyList<Order> imported =
            FileOrderStore.ImportCollection(
                dataFilePath);

        // Відновлюємо колекцію в нове сховище в пам'яті.
        var importedStore =
            new InMemoryOrderStore(imported);

        var importedService =
            new OrderService(importedStore);

        IReadOnlyList<Order> restored =
            importedService.All();

        Console.WriteLine(
            $"Імпортовано {restored.Count} замовлень.");

        Console.WriteLine(
            $"Сума замовлень: " +
            $"{restored.Sum(order => order.Total):F2} " +
            options.Orders.Currency);

        Console.WriteLine(
            $"Кількість товарних позицій: " +
            $"{restored.Sum(order => order.Lines.Count)}");

        return 0;
    }

    // Зберігаємо лабораторну №7.
    if (command.StartsWith(
        "report-",
        StringComparison.Ordinal))
    {
        return OrderReportsDemo.Run(service, args);
    }

    // Зберігаємо лабораторну №8.
    if (command is
        "import" or
        "import-stream" or
        "import-bad" or
        "import-closed" or
        "import-timeout" or
        "import-wait")
    {
        return await OrderImportDemo.RunAsync(
            service,
            command);
    }

    Console.WriteLine(
        $"Невідома команда: {command}");

    return 1;
}
catch (FileNotFoundException ex)
{
    Console.WriteLine(
        $"Файл не знайдено: {ex.FileName ?? ex.Message}");

    return 1;
}
catch (JsonException ex)
{
    Console.WriteLine(
        $"Помилка JSON: {ex.Message}");

    return 1;
}
catch (DomainException ex)
{
    Console.WriteLine(
        $"Помилка даних: {ex.Message}");

    return 1;
}
catch (IOException ex)
{
    Console.WriteLine(
        $"Помилка файлової системи: {ex.Message}");

    return 1;
}
catch (UnauthorizedAccessException ex)
{
    Console.WriteLine(
        $"Немає доступу до файла: {ex.Message}");

    return 1;
}