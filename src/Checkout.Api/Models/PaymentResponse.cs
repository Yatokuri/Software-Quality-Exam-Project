namespace Checkout.Api.Models;

public class PaymentResponse
{
    public required bool Approved { get; set; }
    public string? TransactionId { get; set; }
}