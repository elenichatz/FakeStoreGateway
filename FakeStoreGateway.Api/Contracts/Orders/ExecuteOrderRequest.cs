using System.ComponentModel.DataAnnotations;

namespace FakeStoreGateway.Api.Contracts.Orders;

public class ExecuteOrderRequest
{
    [Range(1, int.MaxValue)]
    public int AccountId { get; set; }
}
