using System.ComponentModel.DataAnnotations;

namespace FakeStoreGateway.Api.Contracts.Orders;

public class DeleteOrderRequest
{
    [Range(1, int.MaxValue)]
    public int AccountId { get; set; }

    [Required]
    [MaxLength(100)]
    public string IdempotencyKey { get; set; } = string.Empty;
}
