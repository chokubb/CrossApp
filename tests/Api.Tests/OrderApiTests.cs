using System.Net;
using System.Net.Http.Json;
using CrossApp.Contracts;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Api.Tests;

public class OrderApiTests
{
    [Fact]
    public async Task PostThenGet_Returns201Then200()
    {
        using var factory =
            new WebApplicationFactory<Program>();

        using HttpClient client = factory.CreateClient();

        var request = new SaveOrderRequest(
            "C-API-TEST",
            new DateTime(
                2026, 11, 30, 12, 0, 0,
                DateTimeKind.Utc),
            [
                new SaveOrderLineRequest(
                    "P-TEST",
                    "Keyboard",
                    30m,
                    2)
            ]);

        HttpResponseMessage post =
            await client.PostAsJsonAsync(
                "/api/orders",
                request);

        Assert.Equal(
            HttpStatusCode.Created,
            post.StatusCode);

        Assert.NotNull(post.Headers.Location);

        HttpResponseMessage get =
            await client.GetAsync(
                post.Headers.Location);

        Assert.Equal(
            HttpStatusCode.OK,
            get.StatusCode);

        OrderResponse? order =
            await get.Content
                .ReadFromJsonAsync<OrderResponse>();

        Assert.NotNull(order);
        Assert.Equal("C-API-TEST", order.CustomerId);
        Assert.Equal(60m, order.Total);
        Assert.Single(order.Lines);
    }

    [Fact]
    public async Task InvalidPost_Returns400WithErrors()
    {
        using var factory =
            new WebApplicationFactory<Program>();

        using HttpClient client = factory.CreateClient();

        var invalid = new SaveOrderRequest(
            "",
            null,
            []);

        HttpResponseMessage response =
            await client.PostAsJsonAsync(
                "/api/orders",
                invalid);

        Assert.Equal(
            HttpStatusCode.BadRequest,
            response.StatusCode);

        string body =
            await response.Content.ReadAsStringAsync();

        Assert.Contains("errors", body);
        Assert.Contains("CustomerId", body);
    }

    [Fact]
    public async Task DeleteThenGet_Returns404()
    {
        using var factory =
            new WebApplicationFactory<Program>();

        using HttpClient client = factory.CreateClient();

        var request = new SaveOrderRequest(
            "C-DELETE-TEST",
            new DateTime(
                2026, 11, 30, 12, 0, 0,
                DateTimeKind.Utc),
            [
                new SaveOrderLineRequest(
                    "P-DELETE",
                    "Mouse",
                    20m,
                    1)
            ]);

        HttpResponseMessage created =
            await client.PostAsJsonAsync(
                "/api/orders",
                request);

        Assert.Equal(
            HttpStatusCode.Created,
            created.StatusCode);

        Assert.NotNull(created.Headers.Location);

        Uri location = created.Headers.Location;

        HttpResponseMessage deleted =
            await client.DeleteAsync(location);

        Assert.Equal(
            HttpStatusCode.NoContent,
            deleted.StatusCode);

        HttpResponseMessage get =
            await client.GetAsync(location);

        Assert.Equal(
            HttpStatusCode.NotFound,
            get.StatusCode);
    }
}