using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using WireMock.Server;

namespace Checkout.Api.Tests.Infrastructure;

public sealed class CheckoutTestEnvironment : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory;

    public WireMockServer InventoryServer { get; }
    public WireMockServer PaymentServer { get; }

    public HttpClient Client { get; }

    public CheckoutTestEnvironment()
    {
        InventoryServer = WireMockServer.Start();
        PaymentServer = WireMockServer.Start();

        _factory = new WebApplicationFactory<Program>();

        Client = _factory
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");

                builder.ConfigureAppConfiguration((context, configuration) =>
                {
                    configuration.AddInMemoryCollection(
                        new Dictionary<string, string?>
                        {
                            ["ExternalApis:Inventory:BaseUrl"] =
                                InventoryServer.Urls[0] + "/",

                            ["ExternalApis:Inventory:TimeoutSeconds"] = "3",

                            ["ExternalApis:Payment:BaseUrl"] =
                                PaymentServer.Urls[0] + "/",

                            ["ExternalApis:Payment:TimeoutSeconds"] = "3"
                        });
                });
            })
            .CreateClient();
    }

    public void Dispose()
    {
        Client.Dispose();
        _factory.Dispose();

        InventoryServer.Dispose();
        PaymentServer.Dispose();
    }
}