using Microsoft.AspNetCore.Mvc;

namespace OrderApi.Orders;

[ApiController]
[Route("orders")]
[InvalidInputFilter]
public sealed class OrderController : ControllerBase
{
    private readonly OrderService _service;

    public OrderController(OrderService service)
    {
        _service = service;
    }

    [HttpPost]
    public ActionResult<Order> Create([FromBody] CreateOrderRequest request)
    {
        var order = _service.Create(request);
        return Created($"/orders/{order.Id}", order);
    }

    [HttpGet]
    public IReadOnlyList<Order> FindAll()
    {
        return _service.FindAll();
    }

    [HttpGet("{id}")]
    public ActionResult<Order> FindById(long id)
    {
        var order = _service.FindById(id);
        if (order is null)
        {
            return NotFound();
        }

        return Ok(order);
    }
}
