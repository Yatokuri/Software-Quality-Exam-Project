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

## Tool Comparison

WireMock.Net provides programmatic configuration, local hosting, request verification and direct control over mock server state.

Postman provides declarative configuration through saved request and response examples, hosted mock endpoints and a graphical interface for inspecting HTTP interactions.

Both tools support simulation of successful responses, business failures, HTTP errors, malformed responses and delayed responses.

| Criterion | Postman | WireMock.Net |
|---|---|---|
| Configuration | Declarative, collection-based | Programmatic, C# |
| Hosting | Postman-hosted mock servers | Locally hosted mock servers |
| Request matching | Saved examples and configurable matching | Programmatic request matchers |
| Request verification | Mock call logs | Programmatic request journal |
| Scenario management | Saved examples and separate collections | Test-specific mock mappings |
| Test isolation | Requires management of shared mock configuration | Programmatically managed mock environments |
| Dependencies | Network access to hosted mock endpoints | Local execution |
| Primary use in this project | Manual exploration and application integration | Automated regression testing |

Both tools successfully simulated external HTTP dependencies in the Checkout application.

WireMock.Net was selected for the automated test suites because its configuration, lifecycle and request verification could be integrated directly into the C# test code.

## Implications for Automated Testing

Both WireMock.Net and Postman can be used to simulate external HTTP dependencies during UI-driven testing.

WireMock.Net was selected for the automated xUnit API integration tests and the Playwright and Selenium end-to-end test suites.

Its programmatic configuration allows individual tests to control external API behavior, verify outgoing requests and isolate scenarios without requiring manual changes to a shared mock configuration.

Postman provided an accessible declarative approach for exploring request matching and manually testing application integration. However, the investigated collection-based implementation required additional configuration to switch between deterministic application-level scenarios.

The investigation demonstrates that HTTP API mocking can support repeatable automated testing and enable controlled testing of external service failures that would otherwise be difficult to reproduce.

## Limitations

The investigation uses a small demonstration application with simulated external services. It does not establish compatibility with actual production inventory or payment providers.

The Postman investigation was limited to collection-based mock servers and manual experiments.

Although Postman supports automated testing, automation of Postman-based scenarios was not investigated in this project.

WireMock.Net was used for the automated API integration and end-to-end test suites.

The observed differences are specific to the investigated configuration and workflow. They do not establish that one mocking tool is universally superior to the other.