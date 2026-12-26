using WireMock.Matchers;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Checkout.MockApis.Servers;

public class PaymentMockServer(int port = 9092) : IDisposable
{
    public WireMockServer Server { get; } = WireMockServer.Start(port);

    public void ConfigureApproved(string transactionId = "TX-12345")
    {
        Server.Given(
            Request.Create()
                .WithPath("/api/payments")
                .UsingPost()
        )
        .RespondWith(
            Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBodyAsJson(new
                {
                    approved = true,
                    transactionId
                })
        );
    }

    public void ConfigureApprovedForAmount(decimal expectedAmount, string expectedCurrency = "DKK", string transactionId = "TX-12345")
    {
        Server.Given(
            Request.Create()
                .WithPath("/api/payments")
                .UsingPost()
                .WithBody(new JsonMatcher(new
                {
                    amount = expectedAmount,
                    currency = expectedCurrency
                }))
        )
        .RespondWith(
            Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBodyAsJson(new
                {
                    approved = true,
                    transactionId
                })
        );
    }

    public void ConfigureDeclined()
    {
        Server.Given(
            Request.Create()
                .WithPath("/api/payments")
                .UsingPost()
        )
        .RespondWith(
            Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBodyAsJson(new
                {
                    approved = false
                })
        );
    }

    public void ConfigureFailure()
    {
        Server.Given(
            Request.Create()
                .WithPath("/api/payments")
                .UsingPost()
        )
        .RespondWith(
            Response.Create()
                .WithStatusCode(500)
                .WithBody("Internal Server Error")
        );
    }

    public void ConfigureTimeout(int delayMilliseconds = 5000)
    {
        Server.Given(
            Request.Create()
                .WithPath("/api/payments")
                .UsingPost()
        )
        .RespondWith(
            Response.Create()
                .WithStatusCode(200)
                .WithDelay(
                    TimeSpan.FromMilliseconds(delayMilliseconds))
                .WithHeader("Content-Type", "application/json")
                .WithBodyAsJson(new
                {
                    approved = true,
                    transactionId = "TX-DELAYED"
                })
        );
    }

    public void ConfigureInvalidResponse()
    {
        Server.Given(
            Request.Create()
                .WithPath("/api/payments")
                .UsingPost()
        )
        .RespondWith(
            Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "application/json")
                .WithBody("{ invalid json }")
        );
    }

    public int GetRequestCount()
    {
        return Server.FindLogEntries(
            Request.Create()
                .WithPath("/api/payments")
                .UsingPost()
        ).Count();
    }

    public int GetMatchingRequestCount(decimal expectedAmount, string expectedCurrency = "DKK")
    {
        return Server.FindLogEntries(
            Request.Create()
                .WithPath("/api/payments")
                .UsingPost()
                .WithBody(new JsonMatcher(new
                {
                    amount = expectedAmount,
                    currency = expectedCurrency
                }))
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