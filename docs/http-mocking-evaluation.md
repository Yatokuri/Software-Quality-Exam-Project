# HTTP API Mocking Evaluation

## Objective

Investigate and compare programmatic HTTP API mocking using WireMock.Net and declarative HTTP API mocking using Postman collection-based mock servers.

Both tools simulate the external Inventory API and Payment API used by the Checkout application.

## Postman Request Body Matching

Request body matching was enabled using the `x-mock-match-request-body` HTTP header. Different request bodies were configured for the saved payment response examples.

| Test case | Actual result |
|---|---|
| Correct amount and currency | HTTP 200 – Payment approved |
| Incorrect amount | HTTP 404 – Not Found |
| Incorrect currency | HTTP 404 – Not Found |
| Missing currency | HTTP 404 – Not Found |
| Incorrect amount with matching disabled | HTTP 200 – Invalid JSON |
| Amount of 200.00 DKK | HTTP 200 – Payment declined |
| Reordered JSON properties | HTTP 200 – Payment approved |
| Different numeric formatting | HTTP 200 – Payment approved |

## Findings

Postman successfully distinguished between valid and invalid request bodies and selected different response examples based on incoming request data.

The experiments also demonstrated that differences in JSON property ordering and equivalent numeric representations did not affect matching for the tested requests.

When strict request body matching was disabled, Postman returned an unintended saved response example. This highlights the importance of explicit mock configuration when designing deterministic and repeatable automated tests.

## Preliminary Tool Comparison

WireMock.Net provides programmatic configuration, local hosting, request verification and direct control over mock server state.

Postman provides declarative configuration through saved request and response examples, hosted mock endpoints and a graphical interface for inspecting HTTP interactions.

Both tools support simulation of successful responses, business failures, HTTP errors, malformed responses and delayed responses.

Further evaluation will investigate application integration and suitability for automated end-to-end testing.

## Limitations

The experiments use a small demonstration application with simulated external services. They do not establish compatibility with actual production inventory or payment providers.

The Postman experiments are limited to collection-based mock servers.

The experiments have been performed manually. Automated regression testing will be implemented in a later stage.

## Application Integration

The Checkout application uses dependency injection and typed HTTP clients with configurable base URLs for its external Inventory and Payment APIs.

ASP.NET Core environment variables were used to switch between locally hosted WireMock.Net servers and Postman-hosted mock servers without modifying the application source code.

The following scenarios were tested through the React user interface:

- Successful checkout with a discount.
- Successful checkout without a discount.
- Successful checkout at the maximum allowed quantity.
- Rejection of an invalid quantity.
- Rejection of a checkout due to insufficient inventory.

The Postman call log was inspected to verify outgoing HTTP requests, including payment amounts and whether the Payment API was contacted.

Separate Postman collections were used to provide deterministic responses without requiring Postman-specific HTTP headers in the application.

This demonstrates how design for testability and externalized configuration allow external dependencies to be substituted without changing application business logic.

## Implications for Automated Testing

Both WireMock.Net and Postman can be used to simulate external HTTP dependencies during UI-driven testing.

However, WireMock.Net provides direct programmatic control over mock configuration, request verification and server state. This makes it a suitable candidate for integration into an automated xUnit and Selenium test suite.

Postman provides an accessible declarative approach, but our collection-based implementation requires additional configuration to switch between deterministic application-level scenarios.

An important limitation of both approaches is that testing against mocked external services does not verify compatibility with the actual external service implementations.