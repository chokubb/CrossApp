using System.Net.Http.Json;
using Web.Contracts;

namespace Web.Services;

public sealed class OrdersApiClient(HttpClient http)
{
    public async Task<List<OrderModel>> ListAsync(
        CancellationToken ct = default)
    {
        var result = new List<OrderModel>();

        for (int page = 1; ; page++)
        {
            OrderPageModel? response =
                await http.GetFromJsonAsync<OrderPageModel>(
                    $"api/orders?page={page}&pageSize=100",
                    ct);

            if (response is null)
                break;

            result.AddRange(response.Items);

            if (response.Items.Count == 0 ||
                result.Count >= response.Total)
            {
                break;
            }
        }

        return result;
    }
}