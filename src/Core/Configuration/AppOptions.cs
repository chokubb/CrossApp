namespace Core.Configuration;

public sealed class AppOptions
{
    public string EnvironmentName { get; set; } = "Development";

    public StorageOptions Storage { get; set; } = new();

    public LoggingOptions Logging { get; set; } = new();

    public OrdersOptions Orders { get; set; } = new();
}

public sealed class StorageOptions
{
    public string DataPath { get; set; } = "data";

    public string FileName { get; set; } = "orders.json";

    public string ResolveFullPath(string baseDir)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(baseDir);
        ArgumentException.ThrowIfNullOrWhiteSpace(DataPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(FileName);

        if (Path.GetFileName(FileName) != FileName)
        {
            throw new ArgumentException(
                "FileName має містити лише назву файла.");
        }

        string directory = Path.IsPathRooted(DataPath)
            ? DataPath
            : Path.Combine(baseDir, DataPath);

        Directory.CreateDirectory(directory);

        return Path.GetFullPath(
            Path.Combine(directory, FileName));
    }
}

public sealed class LoggingOptions
{
    public string MinimumLevel { get; set; } = "Information";
}

public sealed class OrdersOptions
{
    public string Currency { get; set; } = "UAH";
}