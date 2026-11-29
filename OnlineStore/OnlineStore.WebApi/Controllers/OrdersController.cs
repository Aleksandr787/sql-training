using Microsoft.AspNetCore.Mvc;
using OnlineStore.Application.Orders;
using OnlineStore.Application.Orders.Dtos;

namespace OnlineStore.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class OrdersController(IOrderService service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrderDto>>> GetAll(
        CancellationToken ct,
        [FromQuery] bool optimized = false,
        [FromQuery] long? customerId = null)
    {
        return Ok(await service.GetAllAsync(customerId, optimized, ct));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<OrderDto>> GetById(long id, CancellationToken ct)
    {
        return Ok(await service.GetByIdAsync(id, ct));
    }

    [HttpPost]
    public async Task<ActionResult<OrderDto>> Create(CreateOrderRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:long}")]
    public async Task<ActionResult<OrderDto>> Update(long id, UpdateOrderRequest request, CancellationToken ct)
    {
        return Ok(await service.UpdateAsync(id, request, ct));
    }

    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Delete(long id, CancellationToken ct)
    {
        await service.DeleteAsync(id, ct);
        return NoContent();
    }
}
