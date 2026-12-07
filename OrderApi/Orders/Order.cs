namespace OrderApi.Orders;

public sealed record Order(long Id, string Product, int Quantity);
