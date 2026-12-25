export interface Product {
    id: number;
    name: string;
    price: number;
}

export interface CheckoutRequest {
    productId: number;
    quantity: number;
    discountCode: string | null;
}

export interface CheckoutResponse {
    success: boolean;
    message: string;
    errorCode: string | null;
    totalPrice: number;
    transactionId: string | null;
}