using System.Net.Http.Json;
using Checkout.Api.Interfaces;
using Checkout.Api.Models;

namespace Checkout.Api.Clients;

public class InventoryClient : IInventoryClient
{
    private readonly HttpClient _httpClient;

    public InventoryClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<InventoryResponse> GetInventoryAsync(int productId, CancellationToken cancellationToken = default)
    {
        var response = await _httpClient.GetFromJsonAsync<InventoryResponse>($"api/inventory/{productId}", cancellationToken);
        
        return response ?? throw new InvalidDataException("The inventory API returned an empty response.");
    }
}