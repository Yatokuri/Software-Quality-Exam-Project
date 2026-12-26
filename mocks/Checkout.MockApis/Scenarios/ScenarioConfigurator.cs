using Checkout.MockApis.Servers;

namespace Checkout.MockApis.Scenarios;

public class ScenarioConfigurator(InventoryMockServer inventory, PaymentMockServer payment)
{
    private readonly InventoryMockServer _inventory = inventory;
    private readonly PaymentMockServer _payment = payment;

    private static readonly int[] ProductIds =
    {
        1001,
        1002,
        1003
    };

    public void Configure(MockScenario scenario)
    {
        // Remove previous mappings and recorded requests.
        _inventory.Reset();
        _payment.Reset();

        ConfigureInventory(scenario);
        ConfigurePayment(scenario);
    }

    private void ConfigureInventory(MockScenario scenario)
    {
        foreach (var productId in ProductIds)
        {
            switch (scenario)
            {
                case MockScenario.InsufficientStock:
                    _inventory.ConfigureSuccess(productId, 0);
                    break;

                case MockScenario.InventoryFailure:
                    _inventory.ConfigureFailure(productId);
                    break;

                case MockScenario.InventoryTimeout:
                    _inventory.ConfigureTimeout(productId);
                    break;

                case MockScenario.InvalidInventoryResponse:
                    _inventory.ConfigureInvalidResponse(productId);
                    break;

                default:
                    _inventory.ConfigureSuccess(productId, 10);
                    break;
            }
        }
    }

    private void ConfigurePayment(MockScenario scenario)
    {
        switch (scenario)
        {
            case MockScenario.PaymentDeclined:
                _payment.ConfigureDeclined();
                break;

            case MockScenario.PaymentFailure:
                _payment.ConfigureFailure();
                break;

            case MockScenario.PaymentTimeout:
                _payment.ConfigureTimeout();
                break;

            case MockScenario.InvalidPaymentResponse:
                _payment.ConfigureInvalidResponse();
                break;

            case MockScenario.StrictPaymentMatching:
                _payment.ConfigureApprovedForAmount(
                    898.20m,
                    "DKK");
                break;

            default:
                _payment.ConfigureApproved();
                break;
        }
    }
}