using FakeStoreGateway.Api.AsyncProcessing;
using FakeStoreGateway.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace FakeStoreGateway.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController(
    IProductQueryService queryService,
    IBackgroundTaskQueue taskQueue) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var products = await queryService.GetAllAsync(cancellationToken);
        return Ok(products);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var product = await queryService.GetByIdAsync(id, cancellationToken);

        if (product is null)
        {
            return NotFound();
        }

        return Ok(product);
    }

    [HttpPost("sync")]
    public async Task<IActionResult> Sync(CancellationToken cancellationToken)
    {
        var operation = await taskQueue.EnqueueAsync("products.sync", "{}", cancellationToken);
        return AcceptedAtAction("GetById", "Operations", new { id = operation.Id }, new { operationId = operation.Id });
    }
}
