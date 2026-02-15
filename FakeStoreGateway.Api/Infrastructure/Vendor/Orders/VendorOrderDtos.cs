using System.Text.Json.Serialization;

namespace FakeStoreGateway.Api.Infrastructure.Vendor.Orders;

public class VendorOrderUpsertDto
{
    [JsonPropertyName("userId")]
    public int UserId { get; set; }

    [JsonPropertyName("date")]
    public DateTime Date { get; set; }

    [JsonPropertyName("products")]
    public List<VendorOrderProductDto> Products { get; set; } = new();
}

public class VendorOrderProductDto
{
    [JsonPropertyName("productId")]
    public int ProductId { get; set; }

    [JsonPropertyName("quantity")]
    public int Quantity { get; set; }
}

public class VendorOrderResponseDto
{
    [JsonPropertyName("id")]
    public int Id { get; set; }
}
