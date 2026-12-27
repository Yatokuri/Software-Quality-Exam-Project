using System.Globalization;
using System.Text.RegularExpressions;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using WireMock.Server;
using Checkout.Playwright.Tests.Pages;
using Checkout.TestSupport;
using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Checkout.Playwright.Tests;

public class CheckoutUiTests
{
    public static TheoryData<int, string, decimal, decimal>
        SuccessfulCheckoutCases => new()
    {
        { 1002, "", 799.00m, 1598.00m },
        { 1001, "save10", 499.00m, 898.20m }
    };

    [Fact]
    [Trait("Category", "BrowserComparison")]
    public Task Checkout_WithSave10_DisplaysSuccessfulOrder()
    {
        return VerifySuccessfulCheckoutAsync(1001, "SAVE10", 499.00m, 898.20m);
    }

    [Theory]
    [MemberData(nameof(SuccessfulCheckoutCases))]
    public Task Checkout_WithValidInput_DisplaysSuccessfulOrder(
        int productId,
        string discountCode,
        decimal expectedUnitPrice,
        decimal expectedTotal)
    {
        return VerifySuccessfulCheckoutAsync(productId, discountCode, expectedUnitPrice, expectedTotal);
    }

    private static async Task VerifySuccessfulCheckoutAsync(
        int productId,
        string discountCode,
        decimal expectedUnitPrice,
        decimal expectedTotal,
        [CallerMemberName] string testName = "")
    {
        // Arrange
        using var environment = new CheckoutUiMockEnvironment();

        MockScenarios.ConfigureInventorySuccess(environment.InventoryServer, productId: productId);

        MockScenarios.ConfigurePaymentSuccess(environment.PaymentServer, expectedAmount: expectedTotal);

        await RunWithBrowserAsync(async (page, checkoutPage) =>
        {
            // Act
            await checkoutPage.OpenAsync();
            await checkoutPage.SelectProductAsync(productId);
            await checkoutPage.SetQuantityAsync(2);
            await checkoutPage.EnterDiscountAsync(discountCode);

            // Assert the price before checkout.
            await Expect(checkoutPage.UnitPrice).ToContainTextAsync(MoneyPattern(expectedUnitPrice));

            await Expect(checkoutPage.EstimatedTotal).ToContainTextAsync(MoneyPattern(expectedTotal));

            await checkoutPage.SubmitCheckoutAsync();

            // Assert the successful checkout.
            await Expect(checkoutPage.SuccessMessage).ToBeVisibleAsync();

            await Expect(checkoutPage.SuccessMessage).ToContainTextAsync("Order successfully placed!");

            await Expect(checkoutPage.FinalTotal).ToContainTextAsync(MoneyPattern(expectedTotal));

            await Expect(checkoutPage.TransactionId).ToContainTextAsync("TX-12345");

            await Expect(checkoutPage.ErrorMessage).ToBeHiddenAsync();

            Assert.Single(environment.InventoryServer.LogEntries);
            Assert.Single(environment.PaymentServer.LogEntries);
        }, testName);
    }

    [Fact]
    public async Task Checkout_WithUnknownDiscountCode_AppliesNoDiscount()
    {
        // Arrange
        using var environment = new CheckoutUiMockEnvironment();

        await RunWithBrowserAsync(async (page, checkoutPage) =>
        {
            // Act
            await checkoutPage.OpenAsync();
            await checkoutPage.SelectProductAsync(1001);
            await checkoutPage.SetQuantityAsync(2);
            await checkoutPage.EnterDiscountAsync("INVALID");

            // Assert
            await Expect(checkoutPage.DiscountAmount).ToContainTextAsync(MoneyPattern(0.00m));

            await Expect(checkoutPage.EstimatedTotal).ToContainTextAsync(MoneyPattern(998.00m));

            Assert.Empty(environment.InventoryServer.LogEntries);
            Assert.Empty(environment.PaymentServer.LogEntries);
        });
    }

    [Theory]
    [InlineData("0")]
    [InlineData("11")]
    [InlineData("2.5")]
    [InlineData("")]
    public async Task Checkout_WithInvalidQuantity_DisplaysValidationError(string quantity)
    {
        // Arrange
        using var environment = new CheckoutUiMockEnvironment();

        await RunWithBrowserAsync(async (page, checkoutPage) =>
        {
            var checkoutRequests = 0;

            page.Request += (_, request) =>
            {
                if (request.Method == "POST" && new Uri(request.Url).AbsolutePath == "/api/checkout")
                {
                    Interlocked.Increment(ref checkoutRequests);
                }
            };

            // Act
            await checkoutPage.OpenAsync();
            await checkoutPage.SelectProductAsync(1001);
            await checkoutPage.SetQuantityAsync(quantity);
            await checkoutPage.SubmitCheckoutAsync();

            // Assert
            await Expect(checkoutPage.ErrorMessage).ToBeVisibleAsync();

            await Expect(checkoutPage.ErrorMessage).ToContainTextAsync("Quantity must be between 1 and 10");

            await Expect(checkoutPage.SuccessMessage).ToBeHiddenAsync();

            Assert.Equal(0, Volatile.Read(ref checkoutRequests));

            Assert.Empty(environment.InventoryServer.LogEntries);
            Assert.Empty(environment.PaymentServer.LogEntries);
        });
    }

    [Theory]
    [Trait("Category", "BrowserComparison")]
    [InlineData("insufficient-stock", "Insufficient stock.", 0)]
    [InlineData("payment-declined", "Payment was declined.", 1)]
    [InlineData("inventory-timeout", "An external service timed out.", 0)]
    public Task Checkout_WithExternalApiFailure_DisplaysError(
        string scenario, string expectedErrorMessage, int expectedPaymentRequests)
    {
        return VerifyExternalApiFailureAsync(scenario, expectedErrorMessage, expectedPaymentRequests);
    }

    [Theory]
    [InlineData("inventory-http-error", "An external service is unavailable.", 0)]
    [InlineData("invalid-payment-response", "An external service returned an invalid response.", 1)]
    public Task Checkout_WithOtherExternalApiFailure_DisplaysError(string scenario, string expectedErrorMessage, int expectedPaymentRequests)
    {
        return VerifyExternalApiFailureAsync(scenario, expectedErrorMessage, expectedPaymentRequests);
    }

    private static async Task VerifyExternalApiFailureAsync(string scenario, string expectedErrorMessage, int expectedPaymentRequests, [CallerMemberName] string testName = "")
    {
        // Arrange
        using var environment = new CheckoutUiMockEnvironment();

        ConfigureFailureScenario(environment, scenario);

        await RunWithBrowserAsync(async (page, checkoutPage) =>
        {
            // Act
            await checkoutPage.OpenAsync();
            await checkoutPage.SelectProductAsync(1001);
            await checkoutPage.SetQuantityAsync(2);
            await checkoutPage.EnterDiscountAsync("");

            await checkoutPage.SubmitCheckoutAsync();

            if (scenario == "inventory-timeout")
            {
                await Expect(checkoutPage.CheckoutButton).ToBeDisabledAsync();
            }

            // Assert
            await Expect(checkoutPage.ErrorMessage).ToBeVisibleAsync();

            await Expect(checkoutPage.ErrorMessage).ToContainTextAsync(expectedErrorMessage);

            await Expect(checkoutPage.SuccessMessage).ToBeHiddenAsync();

            await Expect(checkoutPage.TransactionId).ToBeHiddenAsync();

            await Expect(checkoutPage.CheckoutButton).ToBeEnabledAsync();

            await AssertSingleRequestAsync(environment.InventoryServer);

            if (scenario == "inventory-http-error")
            {
                var entry = Assert.Single(environment.InventoryServer.LogEntries);

                Assert.NotNull(entry.ResponseMessage);
                Assert.Equal( 500, Convert.ToInt32(entry.ResponseMessage.StatusCode));
            }

            Assert.Equal(expectedPaymentRequests, environment.PaymentServer.LogEntries.Count());
        }, testName);
    }


    private static async Task RunWithBrowserAsync(Func<IPage, CheckoutPage, Task> testAction, [CallerMemberName] string testName = "")
    {
        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();

        var demoMode = Environment.GetEnvironmentVariable("CHECKOUT_UI_DEMO") == "1";

        var traceEnabled = Environment.GetEnvironmentVariable("CHECKOUT_UI_TRACE") == "1";

        

        await using var browser = await playwright.Chromium.LaunchAsync(new()
        {
            Headless = !demoMode,
            SlowMo = demoMode ? 700 : 0,
            Channel = Environment.GetEnvironmentVariable("CHECKOUT_PLAYWRIGHT_CHANNEL")
        });

        await using var context = await browser.NewContextAsync();

        string? tracePath = null;

        if (traceEnabled)
        {
            var traceDirectory = Path.Combine(AppContext.BaseDirectory, "TestResults", "Playwright");

            Directory.CreateDirectory(traceDirectory);

            tracePath = Path.Combine(traceDirectory, $"{testName}-{Guid.NewGuid():N}.zip");

            await context.Tracing.StartAsync(new()
            {
                Screenshots = true,
                Snapshots = true
            });
        }

        Exception? testException = null;

        try
        {
            var page = await context.NewPageAsync();

            var checkoutPage = new CheckoutPage(page);

            await testAction(page, checkoutPage);
        }
        catch (Exception ex)
        {
            testException = ex;
            throw;
        }
        finally
        {
            if (tracePath is not null)
            {
                try
                {
                    await context.Tracing.StopAsync(new()
                    {
                        Path = tracePath
                    });

                    Console.WriteLine($"Playwright trace saved: {tracePath}");
                }
                catch (Exception ex) when (testException is not null)
                {
                    Console.Error.WriteLine($"Could not save Playwright trace: {ex.Message}");
                }
            }
        }
    }

    private static void ConfigureFailureScenario(CheckoutUiMockEnvironment environment, string scenario)
    {
        switch (scenario)
        {
            case "insufficient-stock":
                MockScenarios.ConfigureInventorySuccess(environment.InventoryServer, availableQuantity: 1);
                MockScenarios.ConfigurePaymentSuccess(environment.PaymentServer, expectedAmount: 998.00m);
                break;

            case "payment-declined":
                MockScenarios.ConfigureInventorySuccess(environment.InventoryServer);
                MockScenarios.ConfigurePaymentDeclined(environment.PaymentServer, expectedAmount: 998.00m);
                break;

            case "inventory-http-error":
                MockScenarios.ConfigureInventoryResponse(environment.InventoryServer, statusCode: 500, responseBody: "{}");
                MockScenarios.ConfigurePaymentSuccess(environment.PaymentServer, expectedAmount: 998.00m);
                break;

            case "inventory-timeout":
                MockScenarios.ConfigureInventoryResponse(
                    environment.InventoryServer,
                    statusCode: 200,
                    responseBody: """{"productId":1001,"availableQuantity":10}""",
                    delayMilliseconds: 5000);

                MockScenarios.ConfigurePaymentSuccess(environment.PaymentServer, expectedAmount: 998.00m);
                break;

            case "invalid-payment-response":
                MockScenarios.ConfigureInventorySuccess(environment.InventoryServer);
                MockScenarios.ConfigurePaymentResponse(environment.PaymentServer, expectedAmount: 998.00m, statusCode: 200, responseBody: "{ invalid json }");
                break;

            default:
                throw new ArgumentException($"Unknown mock scenario: {scenario}", nameof(scenario));
        }
    }

    private static Regex MoneyPattern(decimal amount)
    {
        var formatted = amount.ToString("N2", CultureInfo.InvariantCulture);

        var parts = formatted.Split('.');

        var wholeAmount = string.Join(@"[.,\s]?", parts[0].Split(',').Select(Regex.Escape));

        return new Regex($@"(?<!\d){wholeAmount}[.,]{parts[1]}(?!\d)");
    }

    private static async Task AssertSingleRequestAsync(WireMockServer server)
    {
        var stopwatch = Stopwatch.StartNew();
        var timeout = TimeSpan.FromSeconds(5);

        while (!server.LogEntries.Any() && stopwatch.Elapsed < timeout)
        {
            await Task.Delay(50);
        }

        Assert.Single(server.LogEntries);
    }
}