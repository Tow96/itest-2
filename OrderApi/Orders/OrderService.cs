namespace OrderApi.Orders;

public sealed class OrderService
{
    private const int MaxProductLength = 255;
    private const int MaxQuantity = 1000;

    private readonly OrderRepository _repository;

    public OrderService(OrderRepository repository)
    {
        _repository = repository;
    }

    public Order Create(CreateOrderRequest? request)
    {
        if (request is null)
        {
            throw new ArgumentException("Request body is required");
        }

        var product = request.Product is null ? string.Empty : TrimProduct(request.Product);
        if (product.Length == 0)
        {
            throw new ArgumentException("Product is required");
        }

        if (product.Length > MaxProductLength)
        {
            throw new ArgumentException($"Product must be at most {MaxProductLength} characters");
        }

        if (request.Quantity < 1 || request.Quantity > MaxQuantity)
        {
            throw new ArgumentException($"Quantity must be between 1 and {MaxQuantity}");
        }

        return _repository.Create(product, request.Quantity);
    }

    public IReadOnlyList<Order> FindAll()
    {
        return _repository.FindAll();
    }

    public Order? FindById(long id)
    {
        if (id < 1)
        {
            throw new ArgumentException("Order id must be positive");
        }

        return _repository.FindById(id);
    }

    private static string TrimProduct(string product)
    {
        // Match Java String.trim(), which removes only characters through U+0020.
        var start = 0;
        var end = product.Length;
        while (start < end && product[start] <= ' ')
        {
            start++;
        }

        while (end > start && product[end - 1] <= ' ')
        {
            end--;
        }

        return product[start..end];
    }
}
