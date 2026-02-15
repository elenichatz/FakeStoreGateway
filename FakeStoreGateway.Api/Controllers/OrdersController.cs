using System.Text.Json;
using FakeStoreGateway.Api.AsyncProcessing;
using FakeStoreGateway.Api.Contracts.Orders;
using FakeStoreGateway.Api.Services.Orders;
using Microsoft.AspNetCore.Mvc;

namespace FakeStoreGateway.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController(
    IOrderService orderService,
    IBackgroundTaskQueue taskQueue) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(new OrderCreatePayload(request));
        var operation = await taskQueue.EnqueueAsync("orders.create", payload, cancellationToken);
        return AcceptedAtAction("GetById", "Operations", new { id = operation.Id }, new { operationId = operation.Id });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await orderService.GetByIdAsync(id, cancellationToken);
        if (result is null)
        {
            return NotFound();
        }

        return Ok(result);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateOrderRequest request, CancellationToken cancellationToken)
    {
        var existing = await orderService.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        var payload = JsonSerializer.Serialize(new OrderUpdatePayload(id, request));
        var operation = await taskQueue.EnqueueAsync("orders.update", payload, cancellationToken);
        return AcceptedAtAction("GetById", "Operations", new { id = operation.Id }, new { operationId = operation.Id });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(
        int id,
        [FromQuery] int accountId,
        [FromQuery] string idempotencyKey,
        CancellationToken cancellationToken)
    {
        var request = new DeleteOrderRequest
        {
            AccountId = accountId,
            IdempotencyKey = idempotencyKey
        };

        var existing = await orderService.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        var payload = JsonSerializer.Serialize(new OrderDeletePayload(id, request));
        var operation = await taskQueue.EnqueueAsync("orders.delete", payload, cancellationToken);
        return AcceptedAtAction("GetById", "Operations", new { id = operation.Id }, new { operationId = operation.Id });
    }

    [HttpPost("{id:int}/execute")]
    public async Task<IActionResult> Execute(int id, [FromBody] ExecuteOrderRequest request, CancellationToken cancellationToken)
    {
        var existing = await orderService.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        var payload = JsonSerializer.Serialize(new OrderExecutePayload(id, request));
        var operation = await taskQueue.EnqueueAsync("orders.execute", payload, cancellationToken);
        return AcceptedAtAction("GetById", "Operations", new { id = operation.Id }, new { operationId = operation.Id });
    }

    private sealed record OrderCreatePayload(CreateOrderRequest Request);
    private sealed record OrderUpdatePayload(int Id, UpdateOrderRequest Request);
    private sealed record OrderDeletePayload(int Id, DeleteOrderRequest Request);
    private sealed record OrderExecutePayload(int Id, ExecuteOrderRequest Request);
}
