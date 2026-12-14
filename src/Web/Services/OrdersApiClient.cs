using System.Net;
using System.Net.Http.Json;
using CrossApp.Contracts;
using Web.Contracts;

namespace Web.Services;

public sealed class OrdersApiClient(HttpClient http)
{
    // Читання з API; search/sort обробляє саме API.
    public async Task<List<OrderResponse>> ListAsync(
        string? search = null,
        string sort = "newest",
        CancellationToken ct = default)
    {
        var result = new List<OrderResponse>();

        for (int page = 1; ; page++)
        {
            string url = $"api/orders?page={page}&pageSize=100&sort={Uri.EscapeDataString(sort)}";
            if (!string.IsNullOrWhiteSpace(search))
                url += $"&search={Uri.EscapeDataString(search)}";

            using var response = await http.GetAsync(url, ct);
            response.EnsureSuccessStatusCode();
            var data = await response.Content.ReadFromJsonAsync<OrderPageResponse>(
                cancellationToken: ct);

            if (data is null || data.Items.Count == 0)
                break;

            result.AddRange(data.Items);
            if (result.Count >= data.Total)
                break;
        }

        return result;
    }

    public async Task<OrderResponse?> FindAsync(
        string id, CancellationToken ct = default)
    {
        using var response = await http.GetAsync(
            $"api/orders/{Uri.EscapeDataString(id)}", ct);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<OrderResponse>(
            cancellationToken: ct);
    }

    public Task<ApiResult> CreateAsync(
        SaveOrderRequest request, CancellationToken ct = default)
        => SendAsync(HttpMethod.Post, "api/orders", request, ct);

    public Task<ApiResult> UpdateAsync(
        string id, SaveOrderRequest request, CancellationToken ct = default)
        => SendAsync(HttpMethod.Put,
            $"api/orders/{Uri.EscapeDataString(id)}", request, ct);

    public Task<ApiResult> DeleteAsync(
        string id, CancellationToken ct = default)
        => SendAsync(HttpMethod.Delete,
            $"api/orders/{Uri.EscapeDataString(id)}", null, ct);

    private async Task<ApiResult> SendAsync(
        HttpMethod method, string url, SaveOrderRequest? body, CancellationToken ct)
    {
        try
        {
            using var message = new HttpRequestMessage(method, url);
            if (body is not null)
                message.Content = JsonContent.Create(body);

            using var response = await http.SendAsync(message, ct);
            if (response.IsSuccessStatusCode)
                return new ApiResult(true);

            if (response.StatusCode == HttpStatusCode.NotFound)
                return new ApiResult(false, "Запис не знайдено (404). Можливо, його вже видалено.");

            ApiProblem? problem = null;
            if (response.Content.Headers.ContentType?.MediaType
                is "application/problem+json" or "application/json")
            {
                try
                {
                    problem = await response.Content.ReadFromJsonAsync<ApiProblem>(
                        cancellationToken: ct);
                }
                catch (System.Text.Json.JsonException)
                {
                    // Якщо тіло не відповідає ProblemDetails, показуємо HTTP-статус.
                }
            }

            if (response.StatusCode == HttpStatusCode.BadRequest)
                return new ApiResult(false,
                    problem?.Title ?? "Помилка перевірки даних (400).",
                    problem?.Errors);

            if (response.StatusCode == HttpStatusCode.Conflict)
                return new ApiResult(false,
                    problem?.Detail ?? problem?.Title ?? "Операція заборонена (409).",
                    problem?.Errors);

            return new ApiResult(false,
                problem?.Detail ?? $"Сервер повернув {(int)response.StatusCode}.");
        }
        catch (HttpRequestException)
        {
            return new ApiResult(false,
                "API недоступний. Перевірте, чи запущено src/Api на порту 5080.");
        }
        catch (TaskCanceledException) when (!ct.IsCancellationRequested)
        {
            return new ApiResult(false, "Час очікування API вичерпано.");
        }
    }
}
