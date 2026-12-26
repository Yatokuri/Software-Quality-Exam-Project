using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Checkout.MockApis.Servers;

public class InventoryMockServer(int port = 9091) : IDisposable
{
    public WireMockServer Server { get; } = WireMockServer.Start(port);

    public void ConfigureSuccess(int productId, int availableQuantity)
    {
        Server.Given(
            Request.Create()
                .WithPath($"/api/inventory/{productId}")
                .UsingGet()
        )
        .RespondWith(
            Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBodyAsJson(new
                {
                    productId,
                    availableQuantity
                })
        );
    }

    public void ConfigureFailure(int productId)
    {
        Server.Given(
            Request.Create()
                .WithPath($"/api/inventory/{productId}")
                .UsingGet()
        )
        .RespondWith(
            Response.Create()
                .WithStatusCode(500)
                .WithBody("Internal Server Error")
        );
    }

    public void ConfigureTimeout(int productId, int delayMilliseconds = 5000)
    {
        Server.Given(
            Request.Create()
                .WithPath($"/api/inventory/{productId}")
                .UsingGet()
        )
        .RespondWith(
            Response.Create()
                .WithStatusCode(200)
                .WithDelay(
                    TimeSpan.FromMilliseconds(delayMilliseconds))
                .WithHeader("Content-Type", "application/json")
                .WithBodyAsJson(new
                {
                    productId,
                    availableQuantity = 10
                })
        );
    }

    public void ConfigureInvalidResponse(int productId)
    {
        Server.Given(
            Request.Create()
                .WithPath($"/api/inventory/{productId}")
                .UsingGet()
        )
        .RespondWith(
            Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("{ invalid json }")
        );
    }

    public int GetRequestCount(int productId)
    {
        return Server.FindLogEntries(
            Request.Create()
                .WithPath($"/api/inventory/{productId}")
                .UsingGet()
        ).Count();
    }

    public int GetTotalRequestCount()
    {
        return Server.LogEntries.Count();
    }

    public void Reset()
    {
        Server.Reset();
    }

    public void Dispose()
    {
        Server.Dispose();
    }
}