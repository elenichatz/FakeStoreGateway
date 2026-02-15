using System.ComponentModel.DataAnnotations;

namespace FakeStoreGateway.Api.Contracts.Orders;

public class CreateOrderRequest
{
    [Range(1, int.MaxValue)]
    public int AccountId { get; set; }

    [Required]
    [MaxLength(100)]
    public string IdempotencyKey { get; set; } = string.Empty;

    public bool Submit { get; set; }

    [Required]
    [MinLength(1)]
    public List<CreateOrderItemRequest> Items { get; set; } = new();
}

public class CreateOrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}
