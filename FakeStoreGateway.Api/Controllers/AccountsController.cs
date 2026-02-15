using System.Text.Json;
using FakeStoreGateway.Api.AsyncProcessing;
using FakeStoreGateway.Api.Contracts.Accounts;
using FakeStoreGateway.Api.Services.Accounts;
using Microsoft.AspNetCore.Mvc;

namespace FakeStoreGateway.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AccountsController(
    IAccountService accountService,
    IBackgroundTaskQueue taskQueue) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateAccountRequest request, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(new AccountCreatePayload(request));
        var operation = await taskQueue.EnqueueAsync("accounts.create", payload, cancellationToken);
        return AcceptedAtAction("GetById", "Operations", new { id = operation.Id }, new { operationId = operation.Id });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        var account = await accountService.GetByIdAsync(id, cancellationToken);
        if (account is null)
        {
            return NotFound();
        }

        return Ok(account);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateAccountRequest request, CancellationToken cancellationToken)
    {
        var existing = await accountService.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        var payload = JsonSerializer.Serialize(new AccountUpdatePayload(id, request));
        var operation = await taskQueue.EnqueueAsync("accounts.update", payload, cancellationToken);
        return AcceptedAtAction("GetById", "Operations", new { id = operation.Id }, new { operationId = operation.Id });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var existing = await accountService.GetByIdAsync(id, cancellationToken);
        if (existing is null)
        {
            return NotFound();
        }

        var payload = JsonSerializer.Serialize(new AccountDeletePayload(id));
        var operation = await taskQueue.EnqueueAsync("accounts.delete", payload, cancellationToken);
        return AcceptedAtAction("GetById", "Operations", new { id = operation.Id }, new { operationId = operation.Id });
    }

    private sealed record AccountCreatePayload(CreateAccountRequest Request);
    private sealed record AccountUpdatePayload(int Id, UpdateAccountRequest Request);
    private sealed record AccountDeletePayload(int Id);
}
