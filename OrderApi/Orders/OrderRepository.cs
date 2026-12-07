namespace OrderApi.Orders;

public sealed class OrderRepository
{
    private const int MaxOrders = 100;

    private readonly object _gate = new();
    private Order?[] _orders =
    [
        new(1, "Keyboard", 1),
        new(2, "Mouse", 2),
        new(3, "Monitor", 1),
        new(4, "Webcam", 2),
        new(5, "Headphones", 1)
    ];
    private int _nextId;

    public OrderRepository()
    {
        _nextId = _orders.Length + 1;
    }

    public Order Create(string product, int quantity)
    {
        lock (_gate)
        {
            if (_nextId > MaxOrders)
            {
                throw new InvalidOperationException("Order storage is full");
            }

            Array.Resize(ref _orders, _nextId);
            var order = new Order(_nextId++, product, quantity);
            var storageIndex = checked((int)(order.Id - _nextId + 1));
            _orders[storageIndex] = order;
            return order;
        }
    }

    public IReadOnlyList<Order> FindAll()
    {
        lock (_gate)
        {
            return _orders.OfType<Order>().ToArray();
        }
    }

    public Order? FindById(long id)
    {
        lock (_gate)
        {
            return _orders.FirstOrDefault(order => order?.Id == id);
        }
    }
}
