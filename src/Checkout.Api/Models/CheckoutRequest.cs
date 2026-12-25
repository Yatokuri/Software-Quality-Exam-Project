namespace Checkout.Api.Models;

public class CheckoutRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public string? DiscountCode { get; set; }
}