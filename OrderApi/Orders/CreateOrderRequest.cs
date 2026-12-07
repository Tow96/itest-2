namespace OrderApi.Orders;

public sealed record CreateOrderRequest(string? Product, int Quantity);
