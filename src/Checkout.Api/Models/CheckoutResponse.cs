namespace Checkout.Api.Models;

public class CheckoutResponse
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? ErrorCode { get; set; }
    public decimal TotalPrice { get; set; }
    public string? TransactionId { get; set; }
}