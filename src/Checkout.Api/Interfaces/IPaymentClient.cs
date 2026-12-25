using Checkout.Api.Models;

namespace Checkout.Api.Interfaces;

public interface IPaymentClient
{
    Task<PaymentResponse> ProcessPaymentAsync(PaymentRequest request, CancellationToken cancellationToken = default);
}