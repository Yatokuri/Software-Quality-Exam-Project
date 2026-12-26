using System.Text.Json;
using WireMock.Matchers;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Checkout.Api.Tests.Infrastructure;

public static class MockScenarios
{
    public static void ConfigureInventorySuccess(WireMockServer server, int productId = 1001, int availableQuantity = 10)
    {
        server
            .Given(Request.Create()
                .WithPath($"/api/inventory/{productId}")
                .UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    productId,
                    availableQuantity
                }));
    }

    public static void ConfigurePaymentSuccess(WireMockServer server, decimal expectedAmount, string transactionId = "TX-12345")
    {
        var expectedBody = JsonSerializer.Serialize(new
        {
            amount = expectedAmount,
            currency = "DKK"
        });

        server
            .Given(Request.Create()
                .WithPath("/api/payments")
                .UsingPost()
                .WithBody(new JsonMatcher(expectedBody)))
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    approved = true,
                    transactionId
                }));
    }

    public static void ConfigurePaymentDeclined(WireMockServer server, decimal expectedAmount)
    {
        var expectedBody = JsonSerializer.Serialize(new
        {
            amount = expectedAmount,
            currency = "DKK"
        });

        server
            .Given(Request.Create()
                .WithPath("/api/payments")
                .UsingPost()
                .WithBody(new JsonMatcher(expectedBody)))
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    approved = false,
                    transactionId = (string?)null
                }));
    }

    public static void ConfigureInventoryResponse(WireMockServer server, int statusCode, string responseBody, int delayMilliseconds = 0)
    {
        var response = Response.Create()
            .WithStatusCode(statusCode)
            .WithHeader("Content-Type", "application/json")
            .WithBody(responseBody);

        if (delayMilliseconds > 0)
        {
            response = response.WithDelay(delayMilliseconds);
        }

        server
            .Given(Request.Create()
                .WithPath("/api/inventory/1001")
                .UsingGet())
            .RespondWith(response);
    }

    public static void ConfigurePaymentResponse(
        WireMockServer server,
        decimal expectedAmount,
        int statusCode,
        string responseBody,
        int delayMilliseconds = 0)
    {
        var expectedBody = JsonSerializer.Serialize(new
        {
            amount = expectedAmount,
            currency = "DKK"
        });

        var response = Response.Create()
            .WithStatusCode(statusCode)
            .WithHeader("Content-Type", "application/json")
            .WithBody(responseBody);

        if (delayMilliseconds > 0)
        {
            response = response.WithDelay(delayMilliseconds);
        }

        server
            .Given(Request.Create()
                .WithPath("/api/payments")
                .UsingPost()
                .WithBody(new JsonMatcher(expectedBody)))
            .RespondWith(response);
    }
}