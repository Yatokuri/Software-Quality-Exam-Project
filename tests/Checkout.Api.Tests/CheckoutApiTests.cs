using System.Net;
using System.Net.Http.Json;
using Checkout.Api.Models;
using Checkout.Api.Tests.Infrastructure;
using Checkout.TestSupport;

namespace Checkout.Api.Tests;

public class CheckoutApiTests
{
    // Valid quantity test data
    public static TheoryData<int, decimal> ValidQuantities => new()
    {
        { 1, 499.00m },
        { 2, 998.00m },
        { 5, 2495.00m },
        { 9, 4491.00m },
        { 10, 4990.00m }
    };

    // Discount test data
    public static TheoryData<string?, decimal> DiscountCodes => new()
    {
        { "SAVE10", 898.20m },
        { "save10", 898.20m },
        { "SaVe10", 898.20m },
        { "INVALID", 998.00m },
        { null, 998.00m } 
    };

    [Theory]
    [MemberData(nameof(ValidQuantities))]
    public async Task Checkout_WithValidQuantity_ReturnsCorrectPrice(int quantity, decimal expectedTotal)
    {
        // Arrange
        using var environment = new CheckoutTestEnvironment();

        MockScenarios.ConfigureInventorySuccess(environment.InventoryServer);

        MockScenarios.ConfigurePaymentSuccess(environment.PaymentServer, expectedTotal);

        var request = new
        {
            productId = 1001,
            quantity,
            discountCode = ""
        };

        // Act
        using var response = await environment.Client.PostAsJsonAsync("/api/checkout", request);

        // Assert
        await AssertSuccessfulCheckoutAsync(response, environment, expectedTotal);
    }

    [Theory]
    [InlineData(-5)]
    [InlineData(0)]
    [InlineData(11)]
    [InlineData(15)]
    public async Task Checkout_WithInvalidQuantity_ReturnsBadRequest(int quantity)
    {
        // Arrange
        using var environment = new CheckoutTestEnvironment();

        var request = new
        {
            productId = 1001,
            quantity,
            discountCode = ""
        };

        // Act
        using var response = await environment.Client.PostAsJsonAsync("/api/checkout", request);

        // Assert
        await AssertRejectedCheckoutAsync(response, environment, HttpStatusCode.BadRequest, "INVALID_QUANTITY");
    }

    [Fact]
    public async Task Checkout_WithFractionalQuantity_ReturnsBadRequest()
    {
        // Arrange
        using var environment = new CheckoutTestEnvironment();

        var request = new
        {
            productId = 1001,
            quantity = 2.5m,
            discountCode = ""
        };

        // Act
        using var response = await environment.Client.PostAsJsonAsync("/api/checkout", request);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        Assert.Empty(environment.InventoryServer.LogEntries);
        Assert.Empty(environment.PaymentServer.LogEntries);
    }

    [Fact]
    public async Task Checkout_WithMissingQuantity_ReturnsBadRequest()
    {
        // Arrange
        using var environment = new CheckoutTestEnvironment();

        var request = new
        {
            productId = 1001,
            discountCode = ""
        };

        // Act
        using var response = await environment.Client.PostAsJsonAsync("/api/checkout", request);

        // Assert
        await AssertRejectedCheckoutAsync(response, environment, HttpStatusCode.BadRequest, "INVALID_QUANTITY");
    }

    [Fact]
    public async Task Checkout_WithUnknownProduct_ReturnsNotFound()
    {
        // Arrange
        using var environment = new CheckoutTestEnvironment();

        var request = new
        {
            productId = 9999,
            quantity = 2,
            discountCode = ""
        };

        // Act
        using var response = await environment.Client.PostAsJsonAsync("/api/checkout", request);

        // Assert
        await AssertRejectedCheckoutAsync(response, environment, HttpStatusCode.NotFound, "PRODUCT_NOT_FOUND");
    }

    [Fact]
    public async Task GetProducts_ReturnsExpectedCatalogue()
    {
        // Arrange
        using var environment = new CheckoutTestEnvironment();

        // Act
        using var response = await environment.Client.GetAsync("/api/products");

        var products = await response.Content.ReadFromJsonAsync<List<Product>>();

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(products);
        Assert.Equal(3, products.Count);

        Assert.Contains(products, product =>
            product.Id == 1001 &&
            product.Name == "Wireless Headphones" &&
            product.Price == 499.00m);

        Assert.Contains(products, product =>
            product.Id == 1002 &&
            product.Name == "Mechanical Keyboard" &&
            product.Price == 799.00m);

        Assert.Contains(products, product =>
            product.Id == 1003 &&
            product.Name == "Wireless Mouse" &&
            product.Price == 299.00m);

        Assert.Empty(environment.InventoryServer.LogEntries);
        Assert.Empty(environment.PaymentServer.LogEntries);
    }

    [Fact]
    public async Task Checkout_WithAlternativeProduct_ReturnsCorrectPrice()
    {
        // Arrange
        using var environment = new CheckoutTestEnvironment();

        MockScenarios.ConfigureInventorySuccess(environment.InventoryServer, productId: 1002);

        MockScenarios.ConfigurePaymentSuccess(environment.PaymentServer, expectedAmount: 1598.00m);

        var request = new
        {
            productId = 1002,
            quantity = 2,
            discountCode = ""
        };

        // Act
        using var response = await environment.Client.PostAsJsonAsync("/api/checkout", request);

        // Assert
        await AssertSuccessfulCheckoutAsync(response, environment, 1598.00m);
    }

    [Theory]
    [MemberData(nameof(DiscountCodes))]
    public async Task Checkout_WithDiscountCode_ReturnsCorrectPrice(string? discountCode, decimal expectedTotal)
    {
        // Arrange
        using var environment = new CheckoutTestEnvironment();

        MockScenarios.ConfigureInventorySuccess(environment.InventoryServer);

        MockScenarios.ConfigurePaymentSuccess(environment.PaymentServer, expectedTotal);

        var request = new
        {
            productId = 1001,
            quantity = 2,
            discountCode
        };

        // Act
        using var response = await environment.Client.PostAsJsonAsync("/api/checkout", request);

        // Assert
        await AssertSuccessfulCheckoutAsync(response, environment, expectedTotal);
    }

    [Fact] // API-D05
    public async Task Checkout_WithMissingDiscountCode_AppliesNoDiscount()
    {
        // Arrange
        using var environment = new CheckoutTestEnvironment();

        MockScenarios.ConfigureInventorySuccess(environment.InventoryServer);

        MockScenarios.ConfigurePaymentSuccess(environment.PaymentServer, expectedAmount: 998.00m);

        var request = new
        {
            productId = 1001,
            quantity = 2
        };

        // Act
        using var response = await environment.Client.PostAsJsonAsync("/api/checkout", request);

        // Assert
        await AssertSuccessfulCheckoutAsync(response, environment, 998.00m);
    }

    // Reusable assertions for successful checkout responses
    private static async Task AssertSuccessfulCheckoutAsync(
        HttpResponseMessage response,
        CheckoutTestEnvironment environment,
        decimal expectedTotal)
    {
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<CheckoutResponse>();

        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal(expectedTotal, result.TotalPrice);
        Assert.Equal("TX-12345", result.TransactionId);
        Assert.Null(result.ErrorCode);

        Assert.Single(environment.InventoryServer.LogEntries);
        Assert.Single(environment.PaymentServer.LogEntries);
    }

    // Reusable assertions for rejected checkout requests
    private static async Task AssertRejectedCheckoutAsync(
        HttpResponseMessage response,
        CheckoutTestEnvironment environment,
        HttpStatusCode expectedStatus,
        string expectedErrorCode)
    {
        Assert.Equal(expectedStatus, response.StatusCode);

        var result = await response.Content.ReadFromJsonAsync<CheckoutResponse>();

        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Equal(expectedErrorCode, result.ErrorCode);
        Assert.Null(result.TransactionId);

        Assert.Empty(environment.InventoryServer.LogEntries);
        Assert.Empty(environment.PaymentServer.LogEntries);
    }
}