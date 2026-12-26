using System.Globalization;
using OpenQA.Selenium;
using OpenQA.Selenium.Support.UI;

namespace Checkout.Selenium.Tests.Pages;

public class CheckoutPage
{
    private readonly IWebDriver _driver;
    private readonly WebDriverWait _wait;

    public CheckoutPage(IWebDriver driver)
    {
        _driver = driver;

        _wait = new WebDriverWait(driver, TimeSpan.FromSeconds(10));

        _wait.IgnoreExceptionTypes(
            typeof(StaleElementReferenceException));
    }

    private static By TestId(string id)
    {
        return By.CssSelector($"[data-testid='{id}']");
    }

    public string UnitPrice => ReadText("unit-price");

    public string EstimatedTotal => ReadText("estimated-total");

    public string FinalTotal => ReadText("final-total");

    public string SuccessMessage => ReadText("success-message");

    public string ErrorMessage => ReadText("error-message");

    public string TransactionId => ReadText("transaction-id");

    public string DiscountAmount => ReadText("discount-amount");

    public bool IsSuccessVisible => IsVisible("success-message");

    public bool IsErrorVisible => IsVisible("error-message");

    public bool IsTransactionIdVisible => IsVisible("transaction-id");

    public bool IsCheckoutButtonEnabled => _driver.FindElement(TestId("checkout-button")).Enabled;

    public void Open()
    {
        _driver.Navigate().GoToUrl("http://localhost:5173");

        WaitForInteractable("product-select");
    }

    public void SelectProduct(int productId)
    {
        var value = productId.ToString(CultureInfo.InvariantCulture);

        _wait.Until(driver =>
        {
            var element = driver.FindElement(TestId("product-select"));

            if (!element.Displayed || !element.Enabled)
            {
                return false;
            }

            var select = new SelectElement(element);

            if (!select.Options.Any(option => option.GetAttribute("value") == value))
            {
                return false;
            }

            select.SelectByValue(value);

            return true;
        });
    }

    public void SetQuantity(int quantity)
    {
        SetQuantity(quantity.ToString(CultureInfo.InvariantCulture));
    }

    public void SetQuantity(string quantity)
    {
        FillInput("quantity-input", quantity);
    }

    public void EnterDiscount(string discountCode)
    {
        FillInput("discount-input", discountCode);
    }

    public void SubmitCheckout()
    {
        WaitForInteractable("checkout-button").Click();
    }

    private void FillInput(string id, string value)
    {
        var element = WaitForInteractable(id);

        element.SendKeys(Keys.Control + "a");
        element.SendKeys(Keys.Backspace);

        if (!string.IsNullOrEmpty(value))
        {
            element.SendKeys(value);
        }
    }

    private IWebElement WaitForInteractable(string id)
    {
        return _wait.Until(driver =>
        {
            var element = driver.FindElement(TestId(id));

            return element.Displayed && element.Enabled
                ? element
                : null;
        })!;
    }

    private string ReadText(string id)
    {
        return _driver.FindElements(TestId(id))
            .FirstOrDefault(element => element.Displayed)
            ?.Text ?? string.Empty;
    }

    private bool IsVisible(string id)
    {
        return _driver.FindElements(TestId(id))
            .Any(element => element.Displayed);
    }
}