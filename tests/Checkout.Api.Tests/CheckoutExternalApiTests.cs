using System.Net;
using System.Net.Http.Json;
using Checkout.Api.Models;
using Checkout.Api.Tests.Infrastructure;

namespace Checkout.Api.Tests;

public class CheckoutExternalApiTests
{
    [Theory]
    [InlineData(5)]
    [InlineData(6)]
    public async Task Checkout_WithSufficientStock_ReturnsSuccessfulOrder(int availableQuantity)
    {
        // Arrange
        using var environment = new CheckoutTestEnvironment();

        MockScenarios.ConfigureInventorySuccess(environment.InventoryServer, productId: 1001, availableQuantity: availableQuantity);

        MockScenarios.ConfigurePaymentSuccess(environment.PaymentServer, expectedAmount: 2495.00m);

        var request = new
        {
            productId = 1001,
            quantity = 5,
            discountCode = ""
        };

        // Act
        using var response = await environment.Client.PostAsJsonAsync("/api/checkout", request);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<CheckoutResponse>();

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal(2495.00m, result.TotalPrice);
        Assert.Equal("TX-12345", result.TransactionId);
        Assert.Null(result.ErrorCode);

        Assert.Single(environment.InventoryServer.LogEntries);
        Assert.Single(environment.PaymentServer.LogEntries);
    }

    [Theory]
    [InlineData(5, 4)]
    [InlineData(2, 0)]
    public async Task Checkout_WithInsufficientStock_RejectsOrder(int requestedQuantity, int availableQuantity)
    {
        // Arrange
        using var environment = new CheckoutTestEnvironment();

        MockScenarios.ConfigureInventorySuccess(environment.InventoryServer, productId: 1001, availableQuantity: availableQuantity);

        MockScenarios.ConfigurePaymentSuccess(environment.PaymentServer, expectedAmount: 499.00m * requestedQuantity);

        var request = new
        {
            productId = 1001,
            quantity = requestedQuantity,
            discountCode = ""
        };

        // Act
        using var response = await environment.Client.PostAsJsonAsync("/api/checkout", request);

        // Assert
        await AssertFailedCheckoutAsync(response, HttpStatusCode.Conflict, "INSUFFICIENT_STOCK");

        Assert.Single(environment.InventoryServer.LogEntries);
        Assert.Empty(environment.PaymentServer.LogEntries);
    }

    [Fact]
    public async Task Checkout_WithDeclinedPayment_RejectsOrder()
    {
        // Arrange
        using var environment = new CheckoutTestEnvironment();

        MockScenarios.ConfigureInventorySuccess(environment.InventoryServer);

        MockScenarios.ConfigurePaymentDeclined(environment.PaymentServer, expectedAmount: 998.00m);

        var request = new
        {
            productId = 1001,
            quantity = 2,
            discountCode = ""
        };

        // Act
        using var response = await environment.Client.PostAsJsonAsync("/api/checkout", request);

        // Assert
        await AssertFailedCheckoutAsync(response, HttpStatusCode.UnprocessableEntity, "PAYMENT_DECLINED");

        Assert.Single(environment.InventoryServer.LogEntries);
        Assert.Single(environment.PaymentServer.LogEntries);
    }

    private static async Task AssertFailedCheckoutAsync(HttpResponseMessage response, HttpStatusCode expectedStatus, string expectedErrorCode)
    {
        Assert.Equal(expectedStatus, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<CheckoutResponse>();

        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Equal(expectedErrorCode, result.ErrorCode);
        Assert.Null(result.TransactionId);
    }
}