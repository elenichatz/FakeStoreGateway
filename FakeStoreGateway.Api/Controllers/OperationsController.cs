using FakeStoreGateway.Api.AsyncProcessing;
using FakeStoreGateway.Api.Contracts.Operations;
using Microsoft.AspNetCore.Mvc;

namespace FakeStoreGateway.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OperationsController(IBackgroundOperationStore operationStore) : ControllerBase
{
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var operation = await operationStore.GetAsync(id, cancellationToken);
        if (operation is null)
        {
            return NotFound();
        }

        var response = new OperationStatusResponse(
            operation.Id,
            operation.Type,
            operation.Status.ToString(),
            operation.AttemptCount,
            operation.NextAttemptAtUtc,
            operation.SubmittedAtUtc,
            operation.StartedAtUtc,
            operation.CompletedAtUtc,
            operation.Message,
            operation.ResourceId,
            operation.Error);

        return Ok(response);
    }
}
