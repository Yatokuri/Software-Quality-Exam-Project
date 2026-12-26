using System.Text.RegularExpressions;
using Checkout.Playwright.Tests.Pages;
using Checkout.TestSupport;
using static Microsoft.Playwright.Assertions;

namespace Checkout.Playwright.Tests;

public class CheckoutUiTests
{
    [Fact]
    public async Task Checkout_WithSave10_DisplaysSuccessfulOrder()
    {
        // Arrange
        using var environment = new CheckoutUiMockEnvironment();

        MockScenarios.ConfigureInventorySuccess(environment.InventoryServer);

        MockScenarios.ConfigurePaymentSuccess(environment.PaymentServer, expectedAmount: 898.20m);

        using var playwright = await Microsoft.Playwright.Playwright.CreateAsync();

        await using var browser =
            await playwright.Chromium.LaunchAsync(new()
            {
                Headless = false
            });

        var page = await browser.NewPageAsync();

        var checkoutPage = new CheckoutPage(page);

        // Act
        await checkoutPage.OpenAsync();
        await checkoutPage.SelectProductAsync(1001);
        await checkoutPage.SetQuantityAsync(2);
        await checkoutPage.EnterDiscountAsync("SAVE10");

        // Verify the estimated price before submitting.
        await Expect(checkoutPage.EstimatedTotal).ToContainTextAsync(new Regex(@"898[.,]20"));

        await checkoutPage.SubmitCheckoutAsync();

        // Assert
        await Expect(checkoutPage.SuccessMessage).ToBeVisibleAsync();

        await Expect(checkoutPage.SuccessMessage).ToContainTextAsync("Order successfully placed!");

        await Expect(checkoutPage.FinalTotal).ToContainTextAsync(new Regex(@"898[.,]20"));

        await Expect(checkoutPage.TransactionId).ToContainTextAsync("TX-12345");

        Assert.Single(environment.InventoryServer.LogEntries);
        Assert.Single(environment.PaymentServer.LogEntries);
    }
}