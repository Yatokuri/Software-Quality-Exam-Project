namespace Checkout.Api.Models;

public class InventoryResponse
{
    public required int ProductId { get; set; }
    public required int AvailableQuantity { get; set; }
}