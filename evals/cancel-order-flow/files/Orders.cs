public enum OrderStatus { Pending, Paid, Shipped, Cancelled }

public sealed class Order
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid CustomerId { get; init; }
    public decimal Total { get; init; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public string? PaymentId { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
}

public sealed class OrderStore
{
    private readonly Dictionary<Guid, Order> _orders = [];
    public Order? Find(Guid id) => _orders.GetValueOrDefault(id);
    public IReadOnlyCollection<Order> All() => _orders.Values;
    public void Save(Order order) => _orders[order.Id] = order;
}
