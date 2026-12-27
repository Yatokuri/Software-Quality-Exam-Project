# Functional Requirements

## Application overview

The Checkout application is a small web application developed for investigating HTTP API mocking and automated end-to-end testing through a user interface.

The application consists of a React frontend, an ASP.NET Core Web API and two external HTTP API dependencies representing inventory management and payment processing.

## Functional requirements

| ID | Requirement |
|---|---|
| FR01 | The application shall allow users to select a product from a predefined product catalogue. |
| FR02 | The requested quantity shall be an integer between 1 and 10, inclusive. |
| FR03 | The backend shall reject requests containing an unknown product ID. |
| FR04 | The subtotal before discounts shall be calculated by multiplying the product price by the requested quantity. |
| FR05 | The discount code SAVE10 shall reduce the total price by 10%. |
| FR06 | Discount code matching shall be case-insensitive. |
| FR07 | Missing or unrecognized discount codes shall result in no discount. |
| FR08 | The final price shall be rounded to two decimal places using midpoint rounding away from zero. |
| FR09 | The application shall retrieve stock availability from an external inventory API. |
| FR10 | The application shall reject orders when available stock is lower than the requested quantity. |
| FR11 | The application shall submit the final calculated price and currency to an external payment API. |
| FR12 | Payment shall not be attempted if input validation or the inventory check fails. |
| FR13 | The application shall reject orders when payment is declined. |
| FR14 | An order shall only be confirmed when input validation, inventory verification and payment processing succeed. |
| FR15 | Successful checkout responses shall contain the final price and payment transaction ID. |
| FR16 | External HTTP failures shall result in an appropriate error response. |
| FR17 | External HTTP requests exceeding the configured timeout shall result in a timeout error response. |
| FR18 | Invalid external API responses shall result in an appropriate error response. |
| FR19 | The frontend shall display the checkout outcome to the user. |

## Technical requirements

| ID | Requirement |
|---|---|
| TR01 | External API base URLs shall be configurable without modifying application source code. |
| TR02 | External API timeouts shall be configurable. |
| TR03 | External HTTP clients shall be injected through interfaces. |
| TR04 | Business logic shall be separated from API controllers and HTTP client implementations. |
| TR05 | Application-controlled error responses shall contain stable, machine-readable error codes. |
| TR06 | The application shall support automated testing through its REST API and user interface. |

## Delimitation

The application is intended for educational software testing purposes.

It does not implement real payment processing, persistent order storage, authentication, user management or inventory reservation.

External services are simulated using HTTP API mocking frameworks. An order confirmation represents successful completion of the simulated checkout workflow rather than the creation of a persistent commercial order.