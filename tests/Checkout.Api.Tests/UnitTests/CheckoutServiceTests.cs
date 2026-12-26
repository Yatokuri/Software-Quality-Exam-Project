using Checkout.Api.Interfaces;
using Checkout.Api.Models;
using Checkout.Api.Services;
using Moq;
using Xunit;

namespace Checkout.Api.Tests.UnitTests;

public class CheckoutServiceTests
{
    [Fact]
    public async Task Checkout_WithMidpointPrice_RoundsAwayFromZero()
    {
        // Arrange
        var productService = new ProductService();

        var product = productService.GetById(1001);

        Assert.NotNull(product);

        // Modify the product price only within this test.
        product.Price = 199.85m;

        var inventoryMock = new Mock<IInventoryClient>();

        inventoryMock
            .Setup(client => client.GetInventoryAsync(
                1001,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new InventoryResponse
            {
                ProductId = 1001,
                AvailableQuantity = 10
            });

        var paymentMock = new Mock<IPaymentClient>();

        paymentMock
            .Setup(client => client.ProcessPaymentAsync(
                It.IsAny<PaymentRequest>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PaymentResponse
            {
                Approved = true,
                TransactionId = "TX-ROUNDING"
            });

        var checkoutService = new CheckoutService(productService, inventoryMock.Object, paymentMock.Object);

        var request = new CheckoutRequest
        {
            ProductId = 1001,
            Quantity = 1,
            DiscountCode = "SAVE10"
        };

        // Act
        var result = await checkoutService.CheckoutAsync(request);

        // Assert
        Assert.True(result.Success);
        Assert.Equal(179.87m, result.TotalPrice);
        Assert.Equal("TX-ROUNDING", result.TransactionId);
        Assert.Null(result.ErrorCode);

        inventoryMock.Verify(client => client.GetInventoryAsync(1001, It.IsAny<CancellationToken>()), Times.Once);

        paymentMock.Verify(client => client.ProcessPaymentAsync(
            It.Is<PaymentRequest>(payment =>
                payment.Amount == 179.87m &&
                payment.Currency == "DKK"),
            It.IsAny<CancellationToken>()),
            Times.Once);

        inventoryMock.VerifyNoOtherCalls();
        paymentMock.VerifyNoOtherCalls();
    }
}