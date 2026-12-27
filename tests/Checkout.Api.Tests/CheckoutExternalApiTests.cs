using System.Net;
using System.Net.Http.Json;
using System.Diagnostics;
using WireMock.Server;
using Checkout.Api.Models;
using Checkout.Api.Tests.Infrastructure;
using Checkout.TestSupport;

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

    [Theory]
    [InlineData(500, "{}", 0, HttpStatusCode.BadGateway, "API_UNAVAILABLE")]
    [InlineData(200, """{"productId":1001,"availableQuantity":10}""", 5000, HttpStatusCode.GatewayTimeout, "API_TIMEOUT")]
    [InlineData(200, "{ invalid json }", 0, HttpStatusCode.BadGateway, "INVALID_API_RESPONSE")]
    [InlineData(200, """{"productId":1002,"availableQuantity":10}""", 0, HttpStatusCode.BadGateway, "INVALID_API_RESPONSE")]
    [InlineData(200, """{"productId":1001,"availableQuantity":-1}""", 0, HttpStatusCode.BadGateway, "INVALID_API_RESPONSE")]
    [InlineData(200, """{"productId":1001}""", 0, HttpStatusCode.BadGateway, "INVALID_API_RESPONSE")]
    public async Task Checkout_WithInventoryApiFailure_RejectsOrder(
        int externalStatusCode,
        string responseBody,
        int delayMilliseconds,
        HttpStatusCode expectedStatus,
        string expectedErrorCode)
    {
        // Arrange
        using var environment = new CheckoutTestEnvironment();

        MockScenarios.ConfigureInventoryResponse(environment.InventoryServer, externalStatusCode, responseBody, delayMilliseconds);

        MockScenarios.ConfigurePaymentSuccess(environment.PaymentServer, expectedAmount: 998.00m);

        var request = new
        {
            productId = 1001,
            quantity = 2,
            discountCode = ""
        };

        // Act
        using var response = await environment.Client.PostAsJsonAsync("/api/checkout", request);

        // Assert
        await AssertFailedCheckoutAsync(response, expectedStatus, expectedErrorCode);
        await AssertSingleRequestAsync(environment.InventoryServer);

        if (delayMilliseconds == 0)
        {
            AssertMockResponseStatus(environment.InventoryServer, externalStatusCode);
        }

        Assert.Empty(environment.PaymentServer.LogEntries);
    }

    [Theory]
    [InlineData(500, "{}", 0, HttpStatusCode.BadGateway, "API_UNAVAILABLE")]
    [InlineData(200, """{"approved":true,"transactionId":"TX-12345"}""", 5000, HttpStatusCode.GatewayTimeout, "API_TIMEOUT")]
    [InlineData(200, "{ invalid json }", 0, HttpStatusCode.BadGateway, "INVALID_API_RESPONSE")]
    [InlineData(200, """{"transactionId":"TX-12345"}""", 0, HttpStatusCode.BadGateway, "INVALID_API_RESPONSE")]
    [InlineData(200, """{"approved":true}""", 0, HttpStatusCode.BadGateway, "INVALID_API_RESPONSE")]
    public async Task Checkout_WithPaymentApiFailure_RejectsOrder(
        int externalStatusCode,
        string responseBody,
        int delayMilliseconds,
        HttpStatusCode expectedStatus,
        string expectedErrorCode)
    {
        // Arrange
        using var environment = new CheckoutTestEnvironment();

        MockScenarios.ConfigureInventorySuccess(environment.InventoryServer);

        MockScenarios.ConfigurePaymentResponse(
            environment.PaymentServer,
            expectedAmount: 998.00m,
            statusCode: externalStatusCode,
            responseBody: responseBody,
            delayMilliseconds: delayMilliseconds);

        var request = new
        {
            productId = 1001,
            quantity = 2,
            discountCode = ""
        };

        // Act
        using var response = await environment.Client.PostAsJsonAsync("/api/checkout", request);

        // Assert
        await AssertFailedCheckoutAsync(response, expectedStatus, expectedErrorCode);

        Assert.Single(environment.InventoryServer.LogEntries);

        await AssertSingleRequestAsync(environment.PaymentServer);

        if (delayMilliseconds == 0)
        {
            AssertMockResponseStatus(environment.PaymentServer, externalStatusCode);
        }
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

    private static async Task AssertSingleRequestAsync(WireMockServer server)
    {
        var stopwatch = Stopwatch.StartNew();
        var timeout = TimeSpan.FromSeconds(5);

        while (!server.LogEntries.Any() && stopwatch.Elapsed < timeout)
        {
            await Task.Delay(50);
        }

        Assert.Single(server.LogEntries);
    }

    private static void AssertMockResponseStatus(WireMockServer server, int expectedStatusCode)
    {
        var entry = Assert.Single(server.LogEntries);

        Assert.NotNull(entry.ResponseMessage);
        Assert.Equal(expectedStatusCode, Convert.ToInt32(entry.ResponseMessage.StatusCode));
    }
}