using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using FakeStoreGateway.Api.Contracts.Orders;
using FakeStoreGateway.Api.Domain;
using FakeStoreGateway.Api.Infrastructure.Repositories;
using FakeStoreGateway.Api.Infrastructure.Repositories.Orders;
using FakeStoreGateway.Api.Infrastructure.Vendor.Orders;

namespace FakeStoreGateway.Api.Services.Orders;

public class OrderService(
    IOrderRepository orderRepository,
    IAccountRepository accountRepository,
    IProductRepository productRepository,
    IFakeStoreOrderClient vendorOrderClient) : IOrderService
{
    public async Task<OrderResponse> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(request.AccountId, cancellationToken);
        if (account is null)
        {
            throw new OrderBusinessRuleException("Account was not found.");
        }

        var requestPayloadHash = ComputeCreatePayloadHash(request);

        var existing = await orderRepository.GetByAccountAndIdempotencyKeyAsync(
            request.AccountId,
            request.IdempotencyKey,
            cancellationToken);

        if (existing is not null)
        {
            if (!string.Equals(existing.RequestPayloadHash, requestPayloadHash, StringComparison.Ordinal))
            {
                throw new OrderBusinessRuleException(
                    "Idempotency key was already used with a different order payload.");
            }

            return ToResponse(existing);
        }

        var products = await ResolveProductsAsync(
            request.Items.Select(x => (x.ProductId, x.Quantity)).ToList(),
            cancellationToken);

        // A create operation always creates a vendor cart/order, so pending conflict
        // must be checked regardless of draft/submit intent.
        await EnsureNoPendingOrderForSameProductsAsync(request.AccountId, products.Keys, null, cancellationToken);

        var now = DateTime.UtcNow;
        var order = BuildOrder(
            request.AccountId,
            request.IdempotencyKey,
            requestPayloadHash,
            request.Submit,
            now,
            products,
            request.Items.Select(x => (x.ProductId, x.Quantity)).ToList());

        var vendorPayload = ToVendorOrder(account.VendorUserId, order.Items, now);
        order.VendorOrderId = await vendorOrderClient.CreateOrderAsync(vendorPayload, cancellationToken);

        await orderRepository.AddAsync(order, cancellationToken);

        return ToResponse(order);
    }

    public async Task<OrderResponse?> GetByIdAsync(int orderId, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);
        return order is null ? null : ToResponse(order);
    }

    public async Task<OrderResponse?> UpdateAsync(int orderId, UpdateOrderRequest request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);
        if (order is null)
        {
            return null;
        }

        if (order.AccountId != request.AccountId)
        {
            throw new OrderBusinessRuleException("Order does not belong to the provided account.");
        }

        if (IsAlreadySubmitted(order))
        {
            throw new OrderBusinessRuleException("Order can only be updated when not submitted.");
        }

        var account = await accountRepository.GetByIdAsync(order.AccountId, cancellationToken);
        if (account is null)
        {
            throw new OrderBusinessRuleException("Account was not found.");
        }

        var products = await ResolveProductsAsync(
            request.Items.Select(x => (x.ProductId, x.Quantity)).ToList(),
            cancellationToken);

        // Check pending conflict if this update will create a vendor order record.
        if (!order.VendorOrderId.HasValue)
        {
            await EnsureNoPendingOrderForSameProductsAsync(order.AccountId, products.Keys, order.Id, cancellationToken);
        }

        ApplyOrderItemsAndTotals(
            order,
            products,
            request.Items.Select(x => (x.ProductId, x.Quantity)).ToList());

        order.UpdatedAtUtc = DateTime.UtcNow;
        order.Status = request.Submit ? OrderStatus.Pending : OrderStatus.Draft;
        order.SubmittedAtUtc = request.Submit ? DateTime.UtcNow : null;

        var vendorPayload = ToVendorOrder(account.VendorUserId, order.Items, DateTime.UtcNow);

        if (order.VendorOrderId.HasValue)
        {
            await vendorOrderClient.UpdateOrderAsync(order.VendorOrderId.Value, vendorPayload, cancellationToken);
        }
        else
        {
            order.VendorOrderId = await vendorOrderClient.CreateOrderAsync(vendorPayload, cancellationToken);
        }

        await orderRepository.UpdateAsync(order, cancellationToken);

        return ToResponse(order);
    }

    public async Task<bool> DeleteAsync(int orderId, DeleteOrderRequest request, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);
        if (order is null)
        {
            return false;
        }

        if (order.AccountId != request.AccountId)
        {
            throw new OrderBusinessRuleException("Order does not belong to the provided account.");
        }

        if (!string.Equals(order.IdempotencyKey, request.IdempotencyKey, StringComparison.Ordinal))
        {
            throw new OrderBusinessRuleException("Delete request idempotency key does not match order.");
        }

        if (IsAlreadySubmitted(order))
        {
            throw new OrderBusinessRuleException("Order can only be deleted when not submitted.");
        }

        if (order.VendorOrderId.HasValue)
        {
            await vendorOrderClient.DeleteOrderAsync(order.VendorOrderId.Value, cancellationToken);
        }

        await orderRepository.DeleteAsync(order, cancellationToken);
        return true;
    }

    public async Task<OrderExecutionResponse?> ExecuteAsync(int orderId, int accountId, CancellationToken cancellationToken)
    {
        var order = await orderRepository.GetByIdAsync(orderId, cancellationToken);
        if (order is null)
        {
            return null;
        }

        if (order.AccountId != accountId)
        {
            throw new OrderBusinessRuleException("Order does not belong to the provided account.");
        }

        if (order.Items.Count == 0)
        {
            throw new OrderBusinessRuleException("Order cannot be executed without items.");
        }

        if (IsAlreadySubmitted(order))
        {
            throw new OrderBusinessRuleException("Order is already submitted.");
        }

        var account = await accountRepository.GetByIdAsync(order.AccountId, cancellationToken);
        if (account is null)
        {
            throw new OrderBusinessRuleException("Account was not found.");
        }

        await EnsureNoPendingOrderForSameProductsAsync(
            accountId,
            order.Items.Select(x => x.Product?.VendorProductId ?? 0).Where(x => x > 0).Distinct().ToList(),
            order.Id,
            cancellationToken);

        var vendorPayload = ToVendorOrder(account.VendorUserId, order.Items, DateTime.UtcNow);

        if (order.VendorOrderId.HasValue)
        {
            await vendorOrderClient.UpdateOrderAsync(order.VendorOrderId.Value, vendorPayload, cancellationToken);
        }
        else
        {
            order.VendorOrderId = await vendorOrderClient.CreateOrderAsync(vendorPayload, cancellationToken);
        }

        order.Status = OrderStatus.Submitted;
        order.SubmittedAtUtc = DateTime.UtcNow;
        order.UpdatedAtUtc = DateTime.UtcNow;

        await orderRepository.UpdateAsync(order, cancellationToken);

        return new OrderExecutionResponse(
            order.Id,
            order.Status.ToString(),
            order.SubmittedAtUtc.Value);
    }

    private async Task<Dictionary<int, Product>> ResolveProductsAsync(
        IReadOnlyCollection<(int ProductId, int Quantity)> requestedItems,
        CancellationToken cancellationToken)
    {
        var productMap = new Dictionary<int, Product>();

        foreach (var group in requestedItems.GroupBy(x => x.ProductId))
        {
            var product = await productRepository.GetByVendorProductIdAsync(group.Key, cancellationToken);
            if (product is null)
            {
                throw new OrderBusinessRuleException($"Product '{group.Key}' was not found.");
            }

            productMap[group.Key] = product;
        }

        return productMap;
    }

    private async Task EnsureNoPendingOrderForSameProductsAsync(
        int accountId,
        IEnumerable<int> requestedVendorProductIds,
        int? excludeOrderId,
        CancellationToken cancellationToken)
    {
        var internalProductIds = new List<int>();

        foreach (var vendorProductId in requestedVendorProductIds.Distinct())
        {
            var product = await productRepository.GetByVendorProductIdAsync(vendorProductId, cancellationToken);
            if (product is not null)
            {
                internalProductIds.Add(product.Id);
            }
        }

        var hasPendingConflict = await orderRepository.HasPendingOrderForAnyProductAsync(
            accountId,
            internalProductIds,
            excludeOrderId,
            cancellationToken);

        if (hasPendingConflict)
        {
            throw new OrderBusinessRuleException(
                "Account has an existing pending order for at least one selected product.");
        }
    }

    private static Order BuildOrder(
        int accountId,
        string idempotencyKey,
        string requestPayloadHash,
        bool submit,
        DateTime now,
        Dictionary<int, Product> products,
        IReadOnlyCollection<(int ProductId, int Quantity)> requestedItems)
    {
        var order = new Order
        {
            AccountId = accountId,
            IdempotencyKey = idempotencyKey,
            RequestPayloadHash = requestPayloadHash,
            Status = submit ? OrderStatus.Pending : OrderStatus.Draft,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            SubmittedAtUtc = submit ? now : null
        };

        ApplyOrderItemsAndTotals(order, products, requestedItems);
        return order;
    }

    private static void ApplyOrderItemsAndTotals(
        Order order,
        Dictionary<int, Product> products,
        IReadOnlyCollection<(int ProductId, int Quantity)> requestedItems)
    {
        order.Items.Clear();

        var normalizedItems = requestedItems
            .GroupBy(x => x.ProductId)
            .Select(g => (ProductId: g.Key, Quantity: g.Sum(x => x.Quantity)))
            .ToList();

        foreach (var (vendorProductId, quantity) in normalizedItems)
        {
            var product = products[vendorProductId];
            var lineTotal = product.Price * quantity;

            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                Product = product,
                Quantity = quantity,
                UnitPrice = product.Price,
                LineTotal = lineTotal
            });
        }

        var womenQty = order.Items
            .Where(i => string.Equals(i.Product?.Category, "women's clothing", StringComparison.OrdinalIgnoreCase))
            .Sum(i => i.Quantity);

        var subtotal = order.Items.Sum(i => i.LineTotal);
        var jewelryTotal = order.Items
            .Where(i => string.Equals(i.Product?.Category, "jewelery", StringComparison.OrdinalIgnoreCase)
                     || string.Equals(i.Product?.Category, "jewelry", StringComparison.OrdinalIgnoreCase))
            .Sum(i => i.LineTotal);

        var discount = womenQty >= 5 ? jewelryTotal * 0.10m : 0m;

        order.SubtotalAmount = subtotal;
        order.DiscountAmount = decimal.Round(discount, 2, MidpointRounding.AwayFromZero);
        order.TotalAmount = decimal.Round(subtotal - order.DiscountAmount, 2, MidpointRounding.AwayFromZero);
    }

    private static VendorOrderUpsertDto ToVendorOrder(int vendorUserId, IReadOnlyCollection<OrderItem> items, DateTime dateUtc)
    {
        return new VendorOrderUpsertDto
        {
            UserId = vendorUserId,
            Date = dateUtc,
            Products = items
                .Where(x => x.Product is not null)
                .Select(x => new VendorOrderProductDto
                {
                    ProductId = x.Product!.VendorProductId,
                    Quantity = x.Quantity
                })
                .ToList()
        };
    }

    private static string ComputeCreatePayloadHash(CreateOrderRequest request)
    {
        var normalized = new
        {
            request.AccountId,
            request.Submit,
            Items = request.Items
                .GroupBy(x => x.ProductId)
                .Select(g => new { ProductId = g.Key, Quantity = g.Sum(x => x.Quantity) })
                .OrderBy(x => x.ProductId)
                .ToList()
        };

        var json = JsonSerializer.Serialize(normalized);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        return Convert.ToHexString(bytes);
    }

    private static bool IsAlreadySubmitted(Order order)
    {
        return order.Status is OrderStatus.Pending or OrderStatus.Submitted;
    }

    private static OrderResponse ToResponse(Order order)
    {
        return new OrderResponse(
            order.Id,
            order.AccountId,
            order.Status.ToString(),
            order.SubtotalAmount,
            order.DiscountAmount,
            order.TotalAmount,
            order.CreatedAtUtc,
            order.UpdatedAtUtc,
            order.SubmittedAtUtc,
            order.Items.Select(i => new OrderItemResponse(
                i.Product?.VendorProductId ?? 0,
                i.Product?.Title ?? string.Empty,
                i.Product?.Category ?? string.Empty,
                i.Quantity,
                i.UnitPrice,
                i.LineTotal)).ToList());
    }
}
