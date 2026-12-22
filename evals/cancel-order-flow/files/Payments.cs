public interface IPaymentGateway
{
    Task RefundAsync(string paymentId, decimal amount, CancellationToken ct);
}

public sealed class HttpPaymentGateway : IPaymentGateway
{
    // The provider rejects a second refund for the same payment.
    public Task RefundAsync(string paymentId, decimal amount, CancellationToken ct) => Task.CompletedTask;
}
