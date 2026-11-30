using Core;
using Core.Abstractions;
using Core.Storage;

public static class StoreFactory
{
    public static IOrderStore Create(
        string[] args,
        string dataFilePath)
    {
        bool useFile = args.Contains("--file");
        bool useCache = args.Contains("--cache");

        IOrderStore store;

        if (useFile)
        {
            store = new FileOrderStore(dataFilePath);
        }
        else
        {
            store = new InMemoryOrderStore(
                SampleData.Orders());
        }

        if (useCache)
        {
            store = new CachingOrderStore(store);
        }

        return store;
    }
}