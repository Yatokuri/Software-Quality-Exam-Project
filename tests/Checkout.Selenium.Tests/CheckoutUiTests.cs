using System.Globalization;
using System.Text.RegularExpressions;
using Checkout.Selenium.Tests.Pages;
using Checkout.TestSupport;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using OpenQA.Selenium.Support.UI;
using Xunit;

namespace Checkout.Selenium.Tests;

public class CheckoutUiTests
{
    [Fact]
    public void Checkout_WithValidInput_DisplaysSuccessfulOrder()
    {
        // Arrange
        using var environment = new CheckoutUiMockEnvironment();

        MockScenarios.ConfigureInventorySuccess(environment.InventoryServer, productId: 1001);

        MockScenarios.ConfigurePaymentSuccess(environment.PaymentServer, expectedAmount: 898.20m);

        RunWithBrowser((driver, checkoutPage) =>
        {
            var wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));

            wait.IgnoreExceptionTypes(typeof(StaleElementReferenceException));

            var unitPricePattern = MoneyPattern(499.00m);
            var totalPattern = MoneyPattern(898.20m);

            // Act
            checkoutPage.Open();
            checkoutPage.SelectProduct(1001);
            checkoutPage.SetQuantity(2);
            checkoutPage.EnterDiscount("SAVE10");

            // Assert the price before checkout.
            wait.Until(_ => unitPricePattern.IsMatch(checkoutPage.UnitPrice) && totalPattern.IsMatch(checkoutPage.EstimatedTotal));

            Assert.Matches(unitPricePattern, checkoutPage.UnitPrice);

            Assert.Matches(totalPattern, checkoutPage.EstimatedTotal);

            checkoutPage.SubmitCheckout();

            // Wait for the checkout result.
            wait.Until(_ =>
                checkoutPage.SuccessMessage.Contains("Order successfully placed!") &&
                totalPattern.IsMatch(checkoutPage.FinalTotal) &&
                checkoutPage.TransactionId.Contains("TX-12345"));

            // Assert the successful checkout.
            Assert.True(checkoutPage.IsSuccessVisible);

            Assert.Contains("Order successfully placed!", checkoutPage.SuccessMessage);

            Assert.Matches(totalPattern, checkoutPage.FinalTotal);

            Assert.Contains("TX-12345", checkoutPage.TransactionId);

            Assert.False(checkoutPage.IsErrorVisible);

            Assert.Single(environment.InventoryServer.LogEntries);
            Assert.Single(environment.PaymentServer.LogEntries);
        });
    }

    private static void RunWithBrowser(Action<IWebDriver, CheckoutPage> testAction)
    {
        var demoMode = Environment.GetEnvironmentVariable("CHECKOUT_UI_DEMO") == "1";

        var options = new ChromeOptions();

        if (!demoMode)
        {
            options.AddArgument("--headless=new");
        }

        options.AddArgument("--window-size=1280,720");

        using var driver = new ChromeDriver(options);

        var checkoutPage = new CheckoutPage(driver);

        testAction(driver, checkoutPage);
    }

    private static Regex MoneyPattern(decimal amount)
    {
        var formatted = amount.ToString("N2", CultureInfo.InvariantCulture);

        var parts = formatted.Split('.');

        var wholeAmount = string.Join(@"[.,\s]?", parts[0].Split(',').Select(Regex.Escape));

        return new Regex($@"(?<!\d){wholeAmount}[.,]{parts[1]}(?!\d)");
    }
}