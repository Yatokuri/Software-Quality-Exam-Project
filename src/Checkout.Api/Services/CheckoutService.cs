using System.Text.Json;
using Checkout.Api.Interfaces;
using Checkout.Api.Models;

namespace Checkout.Api.Services;

public class CheckoutService
{
    private readonly ProductService _productService;
    private readonly IInventoryClient _inventoryClient;
    private readonly IPaymentClient _paymentClient;

    public CheckoutService(
        ProductService productService,
        IInventoryClient inventoryClient,
        IPaymentClient paymentClient)
    {
        _productService = productService;
        _inventoryClient = inventoryClient;
        _paymentClient = paymentClient;
    }

    public async Task<CheckoutResponse> CheckoutAsync(CheckoutRequest request, CancellationToken cancellationToken = default)
    {
        // Validate quantity
        if (request.Quantity < 1 || request.Quantity > 10)
        {
            return Failure("INVALID_QUANTITY", "Quantity must be between 1 and 10.");
        }

        // Validate product
        var product = _productService.GetById(request.ProductId);

        if (product is null)
        {
            return Failure("PRODUCT_NOT_FOUND", "The selected product does not exist.");
        }

        // Calculate total price
        var totalPrice = product.Price * request.Quantity;

        if (string.Equals(request.DiscountCode, "SAVE10", StringComparison.OrdinalIgnoreCase))
        {
            totalPrice *= 0.90m;
        }

        totalPrice = Math.Round(totalPrice, 2, MidpointRounding.AwayFromZero);

        try
        {
            // Check inventory
            var inventory = await _inventoryClient.GetInventoryAsync(request.ProductId, cancellationToken);

            if (inventory.ProductId != request.ProductId || inventory.AvailableQuantity < 0)
            {
                return Failure("INVALID_API_RESPONSE", "An external service returned an invalid response.");
            }

            if (inventory.AvailableQuantity < request.Quantity)
            {
                return Failure("INSUFFICIENT_STOCK", "Insufficient stock.");
            }

            // Process payment
            var paymentRequest = new PaymentRequest
            {
                Amount = totalPrice,
                Currency = "DKK"
            };

            var payment = await _paymentClient.ProcessPaymentAsync(paymentRequest, cancellationToken);

            if (!payment.Approved)
            {
                return Failure("PAYMENT_DECLINED", "Payment was declined.");
            }

            if (string.IsNullOrWhiteSpace(payment.TransactionId))
            {
                return Failure("INVALID_API_RESPONSE", "An external service returned an invalid response.");
            }

            // Successful checkout
            return new CheckoutResponse
            {
                Success = true,
                Message = "Order successfully placed!",
                TotalPrice = totalPrice,
                TransactionId = payment.TransactionId
            };
        }
        catch (OperationCanceledException)
            when (!cancellationToken.IsCancellationRequested)
        {
            return Failure("API_TIMEOUT", "An external service timed out.");
        }
        catch (HttpRequestException)
        {
            return Failure("API_UNAVAILABLE", "An external service is unavailable.");
        }
        catch (JsonException)
        {
            return Failure("INVALID_API_RESPONSE", "An external service returned an invalid response.");
        }
        catch (InvalidDataException)
        {
            return Failure("INVALID_API_RESPONSE", "An external service returned an invalid response.");
        }
    }

    private static CheckoutResponse Failure(string errorCode, string message)
    {
        return new CheckoutResponse
        {
            Success = false,
            ErrorCode = errorCode,
            Message = message
        };
    }
}