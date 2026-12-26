using Microsoft.Playwright;

namespace Checkout.Playwright.Tests.Pages;

public class CheckoutPage(IPage page)
{
    private readonly IPage _page = page;

    public ILocator ProductSelect => _page.GetByTestId("product-select");

    public ILocator QuantityInput => _page.GetByTestId("quantity-input");

    public ILocator DiscountInput => _page.GetByTestId("discount-input");

    public ILocator CheckoutButton => _page.GetByTestId("checkout-button");

    public ILocator UnitPrice => _page.GetByTestId("unit-price");

    public ILocator DiscountAmount => _page.GetByTestId("discount-amount");

    public ILocator EstimatedTotal => _page.GetByTestId("estimated-total");

    public ILocator FinalTotal => _page.GetByTestId("final-total");

    public ILocator SuccessMessage => _page.GetByTestId("success-message");

    public ILocator ErrorMessage => _page.GetByTestId("error-message");

    public ILocator TransactionId => _page.GetByTestId("transaction-id");

    public async Task OpenAsync()
    {
        await _page.GotoAsync("http://localhost:5173");
    }

    public async Task SelectProductAsync(int productId)
    {
        await ProductSelect.SelectOptionAsync(productId.ToString());
    }

    public async Task SetQuantityAsync(int quantity)
    {
        await QuantityInput.FillAsync(quantity.ToString());
    }

    public async Task SetQuantityAsync(string quantity)
    {
        await QuantityInput.FillAsync(quantity);
    }

    public async Task EnterDiscountAsync(string discountCode)
    {
        await DiscountInput.FillAsync(discountCode);
    }

    public async Task SubmitCheckoutAsync()
    {
        await CheckoutButton.ClickAsync();
    }
}