using WireMock.Server;
using WireMock.Settings;

namespace Checkout.TestSupport;

public sealed class CheckoutUiMockEnvironment : IDisposable
{
    public WireMockServer InventoryServer { get; }
    public WireMockServer PaymentServer { get; }

    public CheckoutUiMockEnvironment()
    {
        InventoryServer = WireMockServer.Start(
            new WireMockServerSettings
            {
                Urls = new[] { "http://localhost:9091/" }
            });

        try
        {
            PaymentServer = WireMockServer.Start(
                new WireMockServerSettings
                {
                    Urls = new[] { "http://localhost:9092/" }
                });
        }
        catch
        {
            InventoryServer.Dispose();
            throw;
        }
    }

    public void Dispose()
    {
        PaymentServer.Dispose();
        InventoryServer.Dispose();
    }
}