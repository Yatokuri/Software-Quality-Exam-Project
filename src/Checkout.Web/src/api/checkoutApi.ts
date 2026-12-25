import type {
    Product,
    CheckoutRequest,
    CheckoutResponse
} from "../types/checkout";

const API_BASE_URL = import.meta.env.VITE_API_BASE_URL || "http://localhost:5000";

export async function getProducts(): Promise<Product[]> {
    const response = await fetch(`${API_BASE_URL}/api/products`);

    if (!response.ok) {
        throw new Error("Unable to load products.");
    }

    return await response.json();
}

export async function checkout(request: CheckoutRequest): Promise<CheckoutResponse> {
    const response = await fetch(
        `${API_BASE_URL}/api/checkout`,
        {
            method: "POST",
            headers: {
                "Content-Type": "application/json"
            },
            body: JSON.stringify(request)
        }
    );

    const result = await response.json();

    if (typeof result?.success !== "boolean" || typeof result?.message !== "string") {
        throw new Error("Unexpected response from the server.");
    }

    return result as CheckoutResponse;
}