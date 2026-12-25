import { useEffect, useState } from "react";
import type { FormEvent } from "react";

import { getProducts, checkout } from "./api/checkoutApi";

import type {
    Product,
    CheckoutResponse
} from "./types/checkout";

import "./App.css";

function App() {
    const [products, setProducts] = useState<Product[]>([]);
    const [productId, setProductId] = useState<number>(0);
    const [quantity, setQuantity] = useState<string>("1");
    const [discountCode, setDiscountCode] = useState("");

    const [loadingProducts, setLoadingProducts] = useState(true);
    const [submitting, setSubmitting] = useState(false);

    const [error, setError] = useState<string | null>(null);
    const [result, setResult] =
        useState<CheckoutResponse | null>(null);

    useEffect(() => {
        async function loadProducts() {
            try {
                const data = await getProducts();

                setProducts(data);

                if (data.length > 0) {
                    setProductId(data[0].id);
                }
            } catch {
                setError("Unable to load products.");
            } finally {
                setLoadingProducts(false);
            }
        }

        void loadProducts();
    }, []);

    const selectedProduct = products.find(
        product => product.id === productId
    );

    const numericQuantity = Number(quantity);

    const validQuantity =
        quantity.trim() !== "" &&
        Number.isInteger(numericQuantity) &&
        numericQuantity >= 1 &&
        numericQuantity <= 10;

    const subtotal = selectedProduct && validQuantity
        ? selectedProduct.price * numericQuantity
        : 0;

    const hasDiscount =
        discountCode.toUpperCase() === "SAVE10";

    const discount = hasDiscount
        ? subtotal * 0.10
        : 0;

    const estimatedTotal = subtotal - discount;

    function clearResult() {
        setError(null);
        setResult(null);
    }

    async function handleCheckout(
        event: FormEvent<HTMLFormElement>
    ) {
        event.preventDefault();

        if (submitting) {
            return;
        }

        clearResult();

        if (!validQuantity) {
            setError("Quantity must be between 1 and 10.");
            return;
        }

        if (!selectedProduct) {
            setError("Please select a product.");
            return;
        }

        setSubmitting(true);

        try {
            const response = await checkout({
                productId,
                quantity: numericQuantity,
                discountCode: discountCode || null
            });

            setResult(response);
        } catch {
            setError("Unable to communicate with the server.");
        } finally {
            setSubmitting(false);
        }
    }

    function formatPrice(price: number): string {
        return `${price.toFixed(2)} DKK`;
    }

    return (
        <main className="checkout-container">
            <h1>Checkout</h1>

            <p className="subtitle">
                Software Quality – Demo application
            </p>

            {loadingProducts && (
                <p role="status">Loading products...</p>
            )}

            <form onSubmit={handleCheckout} noValidate>
                <div className="form-group">
                    <label htmlFor="product">
                        Product
                    </label>

                    <select
                        id="product"
                        data-testid="product-select"
                        value={productId}
                        disabled={loadingProducts || submitting}
                        onChange={event => {
                            setProductId(Number(event.target.value));
                            clearResult();
                        }}
                    >
                        {products.map(product => (
                            <option
                                key={product.id}
                                value={product.id}
                            >
                                {product.name} –{" "}
                                {formatPrice(product.price)}
                            </option>
                        ))}
                    </select>
                </div>

                <div className="form-group">
                    <label htmlFor="quantity">
                        Quantity
                    </label>

                    <input
                        id="quantity"
                        data-testid="quantity-input"
                        type="number"
                        min={1}
                        max={10}
                        step={1}
                        value={quantity}
                        disabled={submitting}
                        onChange={event => {
                            setQuantity(event.target.value);
                            clearResult();
                        }}
                    />

                    <small>
                        Choose a quantity between 1 and 10.
                    </small>
                </div>

                <div className="form-group">
                    <label htmlFor="discount-code">
                        Discount code
                    </label>

                    <input
                        id="discount-code"
                        data-testid="discount-input"
                        type="text"
                        placeholder="Optional discount code"
                        value={discountCode}
                        disabled={submitting}
                        onChange={event => {
                            setDiscountCode(event.target.value);
                            clearResult();
                        }}
                    />

                    {hasDiscount && (
                        <small className="discount-message">
                            10% discount applied.
                        </small>
                    )}
                </div>

                <section
                    className="price-summary"
                    aria-label="Price summary"
                >
                    <div className="price-row">
                        <span>Unit price</span>

                        <span data-testid="unit-price">
                            {formatPrice(selectedProduct?.price ?? 0)}
                        </span>
                    </div>

                    <div className="price-row">
                        <span>Subtotal</span>

                        <span data-testid="subtotal">
                            {formatPrice(subtotal)}
                        </span>
                    </div>

                    <div className="price-row">
                        <span>Discount</span>

                        <span data-testid="discount-amount">
                            -{formatPrice(discount)}
                        </span>
                    </div>

                    <div className="price-row total">
                        <span>Estimated total</span>

                        <span data-testid="estimated-total">
                            {formatPrice(estimatedTotal)}
                        </span>
                    </div>
                </section>

                <button
                    type="submit"
                    data-testid="checkout-button"
                    disabled={
                        submitting ||
                        loadingProducts ||
                        products.length === 0
                    }
                >
                    {submitting
                        ? "Processing..."
                        : "Place order"}
                </button>
            </form>

            {error && (
                <div
                    className="message error"
                    role="alert"
                    data-testid="error-message"
                >
                    {error}
                </div>
            )}

            {result && (
                <div
                    className={
                        `message ${result.success
                            ? "success"
                            : "error"}`
                    }
                    role={result.success ? "status" : "alert"}
                    data-testid={
                        result.success
                            ? "success-message"
                            : "error-message"
                    }
                >
                    <strong>{result.message}</strong>

                    {result.success && (
                        <>
                            <p>
                                Final total:{" "}
                                <span data-testid="final-total">
                                    {formatPrice(result.totalPrice)}
                                </span>
                            </p>

                            <p>
                                Transaction ID:{" "}
                                <span data-testid="transaction-id">
                                    {result.transactionId}
                                </span>
                            </p>
                        </>
                    )}
                </div>
            )}
        </main>
    );
}

export default App;