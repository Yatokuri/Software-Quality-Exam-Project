using Checkout.Api.Models;

namespace Checkout.Api.Interfaces;

public interface IInventoryClient
{
    Task<InventoryResponse> GetInventoryAsync(int productId, CancellationToken cancellationToken = default);
}