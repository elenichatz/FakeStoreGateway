using System.ComponentModel.DataAnnotations;

namespace FakeStoreGateway.Api.Contracts.Orders;

public class UpdateOrderRequest
{
    [Range(1, int.MaxValue)]
    public int AccountId { get; set; }

    public bool Submit { get; set; }

    [Required]
    [MinLength(1)]
    public List<UpdateOrderItemRequest> Items { get; set; } = new();
}

public class UpdateOrderItemRequest
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}
