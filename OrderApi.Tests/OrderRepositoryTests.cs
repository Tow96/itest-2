using OrderApi.Orders;

namespace OrderApi.Tests;

public sealed class OrderRepositoryTests
{
    [Fact]
    public async Task ConcurrentCreatesUseUniqueIdsAndRespectCapacity()
    {
        var repository = new OrderRepository();
        var tasks = Enumerable.Range(0, 95)
            .Select(index => Task.Run(() => repository.Create($"Product {index}", 1)));

        var created = await Task.WhenAll(tasks);
        Assert.Equal(Enumerable.Range(6, 95).Select(id => (long)id),
            created.Select(order => order.Id).Order());

        var ordersBeforeFullRequest = repository.FindAll().ToArray();
        var exception = Assert.Throws<InvalidOperationException>(() => repository.Create("Extra", 1));
        Assert.Equal("Order storage is full", exception.Message);
        Assert.Equal(100, repository.FindById(100)?.Id);
        Assert.Equal(ordersBeforeFullRequest, repository.FindAll());
    }
}
