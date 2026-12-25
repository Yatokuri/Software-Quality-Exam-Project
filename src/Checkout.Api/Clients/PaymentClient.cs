using System.Net.Http.Json;
using Checkout.Api.Interfaces;
using Checkout.Api.Models;

namespace Checkout.Api.Clients;

public class PaymentClient : IPaymentClient
{
    private readonly HttpClient _httpClient;

    public PaymentClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<PaymentResponse> ProcessPaymentAsync(PaymentRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync("api/payments", request, cancellationToken);

        response.EnsureSuccessStatusCode();

        var paymentResponse = await response.Content.ReadFromJsonAsync<PaymentResponse>(cancellationToken: cancellationToken);

        return paymentResponse ?? throw new InvalidDataException("The payment API returned an empty response.");
    }
}