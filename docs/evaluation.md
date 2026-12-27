# Evaluation

## HTTP API mocking

The project investigated Postman Mock Servers and WireMock.Net as approaches to simulating external HTTP API dependencies.

Both approaches enabled controlled responses from the simulated inventory and payment services without requiring implementations of the actual external systems.

### Postman request body matching

| Experiment | Observed result |
|---|---|
| Correct request | 200 – Approved |
| Incorrect amount | 404 – Not Found |
| Incorrect currency | 404 – Not Found |
| Missing currency | 404 – Not Found |
| Request body matching disabled | 200 – Invalid Json |
| Amount of 200.00 | 200 – Declined |
| Reordered JSON properties | 200 – Approved |
| Different numeric formatting | 200 – Approved |

The experiments demonstrated the importance of configuring request matching correctly. Without sufficiently strict matching, a mock server may return a response that does not represent the intended behavior of the external service.

### Postman application integration

The Checkout application was configured to communicate with Postman-hosted inventory and payment mock servers using externalized configuration.

Successful checkout scenarios with and without discounts, maximum quantity validation, invalid quantity rejection and insufficient inventory were manually tested through the React user interface.

The Postman mock call logs were inspected to verify outgoing payment amounts and whether the Payment API was contacted.

Further details are documented in [HTTP API Mocking Evaluation](http-mocking-evaluation.md).

### WireMock.Net

WireMock.Net was used to programmatically configure external API behavior within automated tests. This included successful responses, insufficient inventory, declined payments, HTTP errors, delayed responses and malformed responses.

The request journal enabled verification of interactions with external services, including ensuring that payment was not attempted when inventory verification failed.

WireMock.Net was selected for the automated test suites because its configuration, lifecycle and request verification could be integrated directly into the C# test code.

An important limitation of both mocking approaches is that they do not prove compatibility with the actual external services. Incorrect mock configurations may provide false confidence.

## Automated end-to-end testing

Playwright and Selenium were evaluated using four equivalent checkout scenarios:

- UI-01 – Successful checkout.
- UI-07 – Insufficient stock.
- UI-08 – Declined payment.
- UI-10 – Inventory API timeout.

### Experimental method

Both frameworks executed the same scenarios against the same application and WireMock infrastructure.

Five measured runs were performed per framework following initial verification runs. The tests were executed sequentially in headless mode, without compilation, tracing or demonstration delays. The execution order alternated between frameworks.

Wall-clock execution time included test environment setup and teardown, browser initialization, test execution, test-runner overhead and reporting. The measurements therefore represent the total execution time of the selected automated tests rather than isolated browser automation performance.

Both frameworks were configured to use Google Chrome in headless mode. Playwright used the Chrome browser channel rather than its bundled Chromium browser.

### Execution time results

| Run | Playwright | Selenium |
|---|---:|---:|
| 1 | 8.39 s | 13.41 s |
| 2 | 8.52 s | 12.19 s |
| 3 | 8.49 s | 11.98 s |
| 4 | 8.35 s | 12.02 s |
| 5 | 8.36 s | 12.15 s |
| Mean | 8.42 s | 12.35 s |

Playwright achieved approximately 31.8% lower mean wall-clock execution time under the experimental conditions.

Both frameworks successfully completed all 20 measured test executions.

### Qualitative comparison

| Criterion | Playwright | Selenium |
|---|---|---|
| Synchronization | Automatic waiting and retrying assertions | Explicit conditions using WebDriverWait |
| Implementation | Less explicit synchronization code in our implementation | Additional synchronization code |
| Maintainability | Page Object Model | Page Object Model |
| Diagnostics | Optional traces and Trace Viewer implemented | Test-runner failure messages in our implementation |
| HTTP API mocking | Shared WireMock.Net infrastructure | Shared WireMock.Net infrastructure |
| Reliability | No failures during measured runs | No failures during measured runs |

### Limitations

The experiment was conducted using one application, four representative scenarios and five measured runs per framework.

The inventory timeout scenario contains an intentional delay, which influences the overall execution times.

The results do not establish that Playwright is universally faster or more reliable than Selenium. Browser versions, framework configuration, application complexity and hardware may influence the results.

The experiment measures automated test execution time rather than the runtime performance, scalability or load-handling capabilities of the Checkout application.

### Conclusion

Both frameworks successfully automated the selected end-to-end test scenarios. Playwright demonstrated lower execution times and required less explicit synchronization code in the implemented tests.

HTTP API mocking complemented both frameworks by making external service behavior controllable, repeatable and suitable for automated testing of failure scenarios.