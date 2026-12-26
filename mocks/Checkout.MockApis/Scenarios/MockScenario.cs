namespace Checkout.MockApis.Scenarios;

public enum MockScenario
{
    Success,
    InsufficientStock,
    PaymentDeclined,
    InventoryFailure,
    PaymentFailure,
    InventoryTimeout,
    PaymentTimeout,
    InvalidInventoryResponse,
    InvalidPaymentResponse,
    StrictPaymentMatching
}