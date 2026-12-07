using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using OrderApi.Orders;

namespace OrderApi.Tests;

public sealed class OrderApiTests : IAsyncLifetime
{
    private WebApplication _app = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        _app = Program.CreateApplication(["--environment=Production"]);
        var initialized = false;
        try
        {
            _app.Urls.Clear();
            _app.Urls.Add("http://127.0.0.1:0");
            await _app.StartAsync();
            _client = new HttpClient(new HttpClientHandler { UseProxy = false })
            {
                BaseAddress = new Uri(_app.Urls.Single())
            };
            initialized = true;
        }
        finally
        {
            if (!initialized)
            {
                await _app.DisposeAsync();
            }
        }
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    [Fact]
    public async Task ListsFiveInitialOrders()
    {
        using var response = await _client.GetAsync("/orders");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(new[] { "id", "product", "quantity" },
            json.RootElement[0].EnumerateObject().Select(property => property.Name));

        var orders = await response.Content.ReadFromJsonAsync<Order[]>();
        Assert.Equal(
            new[]
            {
                new Order(1, "Keyboard", 1),
                new Order(2, "Mouse", 2),
                new Order(3, "Monitor", 1),
                new Order(4, "Webcam", 2),
                new Order(5, "Headphones", 1)
            },
            orders);
    }

    // Characterizes the intentional interview bug, rather than the desired behavior.
    [Fact]
    public async Task CreatingAnotherOrderOverwritesThePreviousOrder()
    {
        Assert.Equal(new Order(6, "Desk Lamp", 1), await CreateOrderAsync("Desk Lamp", 1, 6));

        using var first = await _client.GetAsync("/orders/1");
        Assert.Equal(HttpStatusCode.NotFound, first.StatusCode);
        Assert.Equal(new Order(6, "Desk Lamp", 1), await ReadOrderAsync(6));

        Assert.Equal(new Order(7, "Notebook", 2), await CreateOrderAsync("Notebook", 2, 7));

        var orders = await ReadOrdersAsync();
        Assert.Equal(new long[] { 7, 2, 3, 4, 5 }, orders.Select(order => order.Id));
        Assert.Equal(new Order(7, "Notebook", 2), orders[0]);

        using var previous = await _client.GetAsync("/orders/6");
        Assert.Equal(HttpStatusCode.NotFound, previous.StatusCode);
        Assert.Equal(new Order(7, "Notebook", 2), await ReadOrderAsync(7));
    }

    [Fact]
    public async Task UnknownOrderReturnsNotFound()
    {
        using var response = await _client.GetAsync("/orders/999");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(string.Empty, await response.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("-9223372036854775808")]
    public async Task NonPositiveIdReturnsProblemDetails(string id)
    {
        using var response = await _client.GetAsync($"/orders/{id}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("about:blank", json.RootElement.GetProperty("type").GetString());
        Assert.Equal("Bad Request", json.RootElement.GetProperty("title").GetString());
        Assert.Equal(400, json.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Order id must be positive", json.RootElement.GetProperty("detail").GetString());
        Assert.Equal($"/orders/{id}", json.RootElement.GetProperty("instance").GetString());
    }

    [Theory]
    [InlineData("not-a-number")]
    [InlineData("9223372036854775808")]
    public async Task InvalidIdReturnsBadRequest(string id)
    {
        using var response = await _client.GetAsync($"/orders/{id}");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task InvalidOrdersReturnBadRequestWithoutChangingStorage()
    {
        var cases = new (string Body, string Detail)[]
        {
            ("{\"quantity\":1}", "Product is required"),
            ("{\"product\":null,\"quantity\":1}", "Product is required"),
            ("{\"product\":\"   \",\"quantity\":1}", "Product is required"),
            ($"{{\"product\":\"{new string('x', 256)}\",\"quantity\":1}}",
                "Product must be at most 255 characters"),
            ("{\"product\":\"Mouse\",\"quantity\":-1}", "Quantity must be between 1 and 1000"),
            ("{\"product\":\"Mouse\",\"quantity\":0}", "Quantity must be between 1 and 1000"),
            ("{\"product\":\"Mouse\",\"quantity\":1001}", "Quantity must be between 1 and 1000"),
            ("{\"product\":\"Mouse\"}", "Quantity must be between 1 and 1000")
        };

        foreach (var (body, detail) in cases)
        {
            using var content = new StringContent(body, Encoding.UTF8, "application/json");
            using var response = await _client.PostAsync("/orders", content);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal(detail, json.RootElement.GetProperty("detail").GetString());
        }

        foreach (var body in new[] { "", "null", "{", "{\"product\":\"Mouse\",\"quantity\":2147483648}" })
        {
            using var content = new StringContent(body, Encoding.UTF8, "application/json");
            using var response = await _client.PostAsync("/orders", content);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        var orders = await ReadOrdersAsync();
        Assert.Equal(5, orders.Length);
        Assert.Equal(new Order(1, "Keyboard", 1), orders[0]);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(1000)]
    public async Task ValidBoundariesAreAcceptedAndProductIsTrimmed(int quantity)
    {
        var product = new string('x', 255);
        var order = await CreateOrderAsync($" {product} ", quantity, 6);
        Assert.Equal(new Order(6, product, quantity), order);
    }

    [Fact]
    public async Task TrimmingMatchesJavaStringTrim()
    {
        var trimmed = await CreateOrderAsync("\0 Keyboard \u001f", 1, 6);
        Assert.Equal("Keyboard", trimmed.Product);

        var nonBreakingSpace = await CreateOrderAsync("\u00a0", 1, 7);
        Assert.Equal("\u00a0", nonBreakingSpace.Product);
    }

    [Fact]
    public async Task FullStorageReturnsServerErrorWithoutChangingTheLastOrder()
    {
        for (var id = 6; id <= 100; id++)
        {
            using var response = await _client.PostAsJsonAsync("/orders",
                new { product = $"Order {id}", quantity = 1 });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        var ordersBeforeFullRequest = await ReadOrdersAsync();
        using var full = await _client.PostAsJsonAsync("/orders",
            new { product = "One too many", quantity = 1 });
        Assert.Equal(HttpStatusCode.InternalServerError, full.StatusCode);
        Assert.Equal(new Order(100, "Order 100", 1), await ReadOrderAsync(100));
        Assert.Equal(ordersBeforeFullRequest, await ReadOrdersAsync());
    }

    private async Task<Order> CreateOrderAsync(string product, int quantity, long expectedId)
    {
        using var response = await _client.PostAsJsonAsync("/orders", new { product, quantity });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal($"/orders/{expectedId}", response.Headers.Location?.OriginalString);
        return Assert.IsType<Order>(await response.Content.ReadFromJsonAsync<Order>());
    }

    private async Task<Order> ReadOrderAsync(long id)
    {
        using var response = await _client.GetAsync($"/orders/{id}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return Assert.IsType<Order>(await response.Content.ReadFromJsonAsync<Order>());
    }

    private async Task<Order[]> ReadOrdersAsync()
    {
        using var response = await _client.GetAsync("/orders");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return Assert.IsType<Order[]>(await response.Content.ReadFromJsonAsync<Order[]>());
    }
}
