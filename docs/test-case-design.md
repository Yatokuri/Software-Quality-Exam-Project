# Test Case Design — Checkout application

## 1. Purpose and scope

The Checkout application is a small system developed for investigating HTTP API mocking and automated end-to-end testing through a web user interface. This document derives test cases from the functional and technical requirements in [Requirements.md](Requirements.md).

The system under test consists of the real React frontend and ASP.NET Core Web API. Inventory and payment are external HTTP dependencies replaced by controlled mock servers.

WireMock.Net and Postman mock servers were investigated as alternatives for simulating HTTP dependencies. WireMock.Net was selected for automated testing because test setup, teardown and request verification can be performed programmatically.

Playwright and Selenium were used for browser automation. Selenium is covered in the course, while Playwright provides an additional technology to investigate. Playwright was used for the broader UI test suite, while Selenium was used for a smaller, equivalent subset of scenarios.

The tests are designed from the requirements (specification-based techniques), with a review of the implementation to check feasibility and select suitable test data. API and UI behavior are asserted externally. Request journal verification also observes interactions with external dependencies.

**Status:** Implemented and executed. The completed automated test suites contain 54 test cases. Execution results are summarized in section 11. Manual HTTP mock experiments provide separate supporting evidence.

The test design and execution results do not represent measured code or branch coverage.

### Delimitation

These are controlled integration/API tests and UI-driven end-to-end tests of the application with simulated external services. They do not prove compatibility with real payment or inventory providers, actual payment processing, persistent order creation, inventory reservation, security or production performance. Automated tests against real external providers would provide additional confidence but are outside scope.

## 2. Test environment and common data

| Component | Local address / tool |
|---|---|
| Frontend | http://localhost:5173 |
| Checkout API | http://localhost:5000 |
| Manual inventory mock | http://localhost:9091 |
| Manual payment mock | http://localhost:9092 |
| Automated HTTP mocks | WireMock.Net |
| API integration testing | xUnit, WebApplicationFactory and WireMock.Net |
| Focused service testing | xUnit and Moq |
| UI automation | Playwright and Selenium |
| Manual HTTP mock investigation | Postman and WireMock.Net |

The standalone mock application and automated browser tests use fixed mock server ports 9091 and 9092.

The automated API integration tests use dynamically allocated mock server ports, with the backend configuration overridden through WebApplicationFactory.

The Playwright and Selenium test suites must be executed separately because they use the same fixed mock server ports.

| Product ID | Product | Unit price (DKK) |
|---|---|---:|
| 1001 | Wireless Headphones | 499.00 |
| 1002 | Mechanical Keyboard | 799.00 |
| 1003 | Wireless Mouse | 299.00 |

Default checkout input unless a test specifies otherwise:

- Product ID: 1001.
- Quantity: 2.
- Discount code: empty string (no discount).
- Expected amount without discount: 998.00 DKK.
- Expected amount with SAVE10: 898.20 DKK.
- Default inventory response: correct product ID, available quantity 10.
- Default payment response: approved, transaction ID TX-12345.
- Currency submitted to payment: DKK.

### Test isolation and assertions

1. Use fresh mock server instances or reset existing mock server mappings and request journals before each case. Configure precisely the responses required for that case; do not stack conflicting mappings.
2. Start the real application with external API addresses pointing to the appropriate mock servers. Keep real external services out of tests.
3. Execute the test and assert the specified outcome, not merely that the call completed.
4. Where applicable, verify the number of outgoing inventory and payment calls, the inventory product ID, and the payment request body (expected amount and DKK).
5. For successful API responses, assert HTTP 200, success=true, the exact final price and the configured transaction ID. For application-controlled errors, assert the status, success=false and stable error code; ensure no successful transaction ID is returned.
6. For timeout tests, use a configured delay longer than the HTTP timeout. Do not use fixed sleeps in browser tests. Request journal counts in canceled/delayed requests may need bounded polling or an explicit arrival signal; finish or isolate the delayed request before resetting shared mocks.
7. Do not run tests that modify the same mock servers in parallel. Use fresh mocks/ports per test or disable parallel execution for shared fixtures. Give each UI test a fresh browser session or reset its state.
8. Keep assertions independent of test execution order. Use condition-based waits for asynchronous operations and report genuine failures.

In the tables below, I/P denotes the expected number of outgoing inventory/payment requests. A dash means not applicable. A timeout count denotes expected attempted requests; its observation must account for the timing issue above.

## 3. Equivalence class testing (ECT)

Equivalence classes represent inputs expected to exhibit similar behavior. Representatives are used rather than exhaustively testing every value.

| Input | Partition | Representative | Expected behavior | Test IDs |
|---|---|---|---|---|
| Product ID | Known | 1001 | Eligible for checkout | API-Q03 |
| Product ID | Known, alternate product | 1002 | Correct selected product price | API-P03, UI-02 |
| Product ID | Unknown | 9999 | Reject before inventory or payment | API-P01 |
| Quantity | Integer below 1 | -5 | Reject | API-Q01 |
| Quantity | Integer 1–10 | 5 | Accept if stock and payment succeed | API-Q05 |
| Quantity | Integer above 10 | 15 | Reject | API-Q09 |
| Quantity | Non-integer | 2.5 | Reject invalid request/input | API-Q10, UI-06 |
| Quantity | Missing/empty | Omitted JSON property / empty UI field | Reject | API-Q11, UI-06 |
| Discount code | Recognized | SAVE10 | 10% discount | API-D01 |
| Discount code | Recognized, alternative casing | save10, SaVe10 | Same 10% discount | API-D02–D03 |
| Discount code | Unrecognized | INVALID | No discount | API-D04 |
| Discount code | Empty, omitted or null | Empty string / omitted / null | No discount | API-Q04, API-D05–D06 |
| Inventory | Sufficient | Stock 6, quantity 5 | Continue to payment | API-S03 |
| Inventory | Insufficient | Stock 4, quantity 5 | Reject, no payment | API-S01 |
| Payment | Approved with transaction ID | true, TX-12345 | Confirm checkout | API-Q04 |
| Payment | Declined | false | Reject checkout | API-F08 |
| External response | HTTP error / timeout / malformed or invalid data | See section 6 | Reject with appropriate error | API-F01–F06, API-V01–V05 |

## 4. Boundary value testing (BVT)

The quantity requirement is an inclusive range from 1 to 10. Testing on and immediately around both boundaries is more useful than randomly selecting quantities.

| Boundary | Below | On | Above |
|---|---|---|---|
| Minimum quantity 1 | 0 — reject | 1 — accept | 2 — accept |
| Maximum quantity 10 | 9 — accept | 10 — accept | 11 — reject |

Corresponding cases: API-Q02, Q03, Q04, Q06, Q07 and Q08.

Inventory is a relational boundary: available stock must be greater than or equal to requested quantity. Hold requested quantity at 5 and vary stock.

| Available stock | Relation to requested quantity | Expected outcome |
|---:|---|---|
| 4 | Below | Reject, no payment |
| 5 | Equal | Proceed to payment |
| 6 | Above | Proceed to payment |

Corresponding cases: API-S01–S03. Boundary testing here complements ECT; it does not replace checking external failures.

## 5. Decision table-based testing

The checkout is sequential. A failed earlier condition prevents later conditions from being evaluated. The following reduced decision table covers the important feasible rules, without enumerating irrelevant combinations.

Y = yes; N = no; – = not evaluated or irrelevant. An inventory/payment response is usable if the relevant HTTP operation and response validation succeed. For a declined payment, a transaction ID is not required.

| Conditions/actions | R1 | R2 | R3 | R4 | R5 | R6 | R7 |
|---|---|---|---|---|---|---|---|
| Quantity valid | N | Y | Y | Y | Y | Y | Y |
| Product exists | – | N | Y | Y | Y | Y | Y |
| Inventory response usable | – | – | N | Y | Y | Y | Y |
| Sufficient stock | – | – | – | N | Y | Y | Y |
| Payment response usable | – | – | – | – | N | Y | Y |
| Payment approved | – | – | – | – | – | N | Y |
| Request inventory | N | N | Y | Y | Y | Y | Y |
| Request payment | N | N | N | N | Y | Y | Y |
| Confirm order | N | N | N | N | N | N | Y |
| Expected result | Invalid quantity | Unknown product | Inventory error | Insufficient stock | Payment error | Declined | Success |

| Rule | Representative case(s) |
|---|---|
| R1 | API-Q02, API-Q08 |
| R2 | API-P01 |
| R3 | API-F01, F03, F05; API-V01–V03 |
| R4 | API-S01 |
| R5 | API-F02, F04, F06; API-V04–V05 |
| R6 | API-F08 |
| R7 | API-Q04, API-D01 |

This table is particularly useful for FR12 and FR14: it verifies both what the application does and what it must not do after a failure.

## 6. Automated API test cases

Unless otherwise specified, submit POST /api/checkout with the default data from section 2. Amounts are decimal values in DKK; formatting in JSON need not preserve trailing zeros.

### 6.1 Quantity validation

Use default stock of 10 and approved payment. For numeric inputs, pass JSON numbers, not quoted strings.

| ID | Quantity | Expected HTTP status | Expected code / final price | I/P | Requirement |
|---|---:|---:|---|---|---|
| API-Q01 | -5 | 400 | INVALID_QUANTITY | 0/0 | FR02, FR12 |
| API-Q02 | 0 | 400 | INVALID_QUANTITY | 0/0 | FR02, FR12 |
| API-Q03 | 1 | 200 | 499.00 | 1/1 | FR02, FR04 |
| API-Q04 | 2 | 200 | 998.00 | 1/1 | FR02, FR04, FR11, FR14–15 |
| API-Q05 | 5 | 200 | 2495.00 | 1/1 | FR02, FR04 |
| API-Q06 | 9 | 200 | 4491.00 | 1/1 | FR02, FR04 |
| API-Q07 | 10 | 200 | 4990.00 | 1/1 | FR02, FR04 |
| API-Q08 | 11 | 400 | INVALID_QUANTITY | 0/0 | FR02, FR12 |
| API-Q09 | 15 | 400 | INVALID_QUANTITY | 0/0 | FR02, FR12 |
| API-Q10 | 2.5 | 400 | Request/model validation error | 0/0 | FR02, FR12 |
| API-Q11 | Omitted | 400 | INVALID_QUANTITY or framework validation response, depending on binding | 0/0 | FR02, FR12 |

A fractional quantity cannot be deserialized into the integer Quantity property. The expected 400 in API-Q10 may therefore come from ASP.NET Core rather than the checkout service. Do not require the custom error code in this case. Send deliberately constructed JSON for API-Q10 and Q11 rather than a strongly typed integer DTO. For Q11, record the actual binding behavior; the current non-nullable integer property normally defaults to zero when omitted.

### 6.2 Products and discounts

| ID | Input/action | Expected HTTP status | Expected result | I/P | Requirement |
|---|---|---:|---|---|---|
| API-P01 | Product 9999 | 404 | PRODUCT_NOT_FOUND | 0/0 | FR03, FR12 |
| API-P02 | GET product catalogue (GET /api/products) | 200 | All three expected product IDs, names and prices | 0/0 | FR01 |
| API-P03 | Checkout product 1002, quantity 2 | 200 | 1598.00 | 1/1 | FR01, FR04, FR09, FR11 |
| API-D01 | SAVE10 | 200 | 898.20 | 1/1 | FR05 |
| API-D02 | save10 | 200 | 898.20 | 1/1 | FR06 |
| API-D03 | SaVe10 | 200 | 898.20 | 1/1 | FR06 |
| API-D04 | INVALID | 200 | 998.00 | 1/1 | FR07 |
| API-D05 | Omit discountCode | 200 | 998.00 | 1/1 | FR07 |
| API-D06 | discountCode: null | 200 | 998.00 | 1/1 | FR07 |

The empty discount is already covered by API-Q04. For every successful checkout, assert the exact amount in the payment request as well as the final price in the response.

### 6.3 Inventory stock boundaries

Quantity = 5, product = 1001, no discount. Configure the specified inventory response and default approved payment.

| ID | Available quantity | Expected HTTP status | Expected code / final price | I/P | Requirement |
|---|---:|---:|---|---|---|
| API-S01 | 4 | 409 | INSUFFICIENT_STOCK | 1/0 | FR09, FR10, FR12 |
| API-S02 | 5 | 200 | 2495.00 | 1/1 | FR09, FR10, FR14 |
| API-S03 | 6 | 200 | 2495.00 | 1/1 | FR09, FR10, FR14 |

The inventory request must target the chosen product, not merely any product. A successful response for an unrelated product is not sufficient.

### 6.4 External API failures

The non-failing dependency is configured to succeed. For the delay cases, configure the failing service to delay five seconds, with a three-second client timeout.

| ID | Mock scenario | Expected HTTP status | Expected error code | I/P | Requirement |
|---|---|---:|---|---|---|
| API-F01 | Inventory HTTP 500 | 502 | API_UNAVAILABLE | 1/0 | FR12, FR16 |
| API-F02 | Payment HTTP 500 | 502 | API_UNAVAILABLE | 1/1 | FR16 |
| API-F03 | Inventory timeout | 504 | API_TIMEOUT | 1/0 | FR12, FR17 |
| API-F04 | Payment timeout | 504 | API_TIMEOUT | 1/1 | FR17 |
| API-F05 | Inventory malformed JSON | 502 | INVALID_API_RESPONSE | 1/0 | FR12, FR18 |
| API-F06 | Payment malformed JSON | 502 | INVALID_API_RESPONSE | 1/1 | FR18 |
| API-F07 | Inventory out of stock (0) | 409 | INSUFFICIENT_STOCK | 1/0 | FR10, FR12 |
| API-F08 | Payment declines (HTTP 200, approved=false) | 422 | PAYMENT_DECLINED | 1/1 | FR13, FR14 |

Notice that HTTP 200 from the payment provider is not necessarily a successful checkout. The business decision in its response must also be evaluated.

### 6.5 Syntactically valid but invalid responses

These test cases investigate syntactically valid JSON responses that violate the expected external API response contract or semantic constraints.

| ID | Mock response | Expected HTTP status | Expected error code | I/P | Requirement |
|---|---|---:|---|---|---|
| API-V01 | Inventory: productId 1002, availableQuantity 10 (requested 1001) | 502 | INVALID_API_RESPONSE | 1/0 | FR12, FR18 |
| API-V02 | Inventory: productId 1001, availableQuantity -1 | 502 | INVALID_API_RESPONSE | 1/0 | FR12, FR18 |
| API-V03 | Inventory: productId 1001, missing availableQuantity | 502 | INVALID_API_RESPONSE | 1/0 | FR12, FR18 |
| API-V04 | Payment: transactionId TX-12345, missing approved | 502 | INVALID_API_RESPONSE | 1/1 | FR18 |
| API-V05 | Payment: approved=true, missing transactionId | 502 | INVALID_API_RESPONSE | 1/1 | FR14, FR15, FR18 |

These cases distinguish malformed JSON from valid JSON that does not satisfy the expected response contract or semantic constraints.

## 7. Focused test for midpoint rounding

The current catalogue contains only whole-DKK prices. Applying SAVE10 to these prices cannot produce a midpoint at the third decimal place. Testing the existing products alone would not demonstrate midpoint rounding away from zero (FR08).

| ID | Setup | Expected result | Requirement |
|---|---|---|---|
| UNIT-R01 | Fresh ProductService fixture with product price 199.85, quantity 1, SAVE10, sufficient inventory and approved payment | Unrounded value 179.865; final price 179.87; payment amount 179.87 DKK | FR05, FR08, FR11 |

The focused rounding test uses an isolated product catalogue with a test-specific product price. The inventory and payment interfaces are substituted using Moq.

The test verifies both the returned final price and the amount submitted to the payment dependency without modifying the production product catalogue.

This midpoint is useful because rounding to nearest even would produce 179.86 instead, making the test sensitive to the required rounding strategy.

## 8. Automated UI end-to-end test cases

Use the real frontend, real checkout backend and programmatically configured external HTTP mocks. Perform actions as a user would through browser automation; do not call the checkout endpoint directly in place of interacting with the form. Programmatic mock setup and journal verification are permitted.

Use a Page Object to encapsulate selectors and browser interactions. The test methods own the scenario and assertions. Prefer the existing data-testid attributes over fragile CSS paths and avoid fixed waits. Relevant IDs include product-select, quantity-input, discount-input, unit-price, subtotal, discount-amount, estimated-total, checkout-button, error-message, success-message, final-total and transaction-id.

| ID | User actions / scenario | Expected visible result | I/P | Requirements |
|---|---|---|---|---|
| UI-01 | Load page, select product 1001, quantity 2, SAVE10, submit; default success mocks | Estimated and final total 898.20 DKK, confirmation, transaction ID TX-12345 | 1/1 | FR04–05, FR09, FR11, FR14–15, FR19 |
| UI-02 | Select product 1002, quantity 2, no discount, submit | Unit price 799.00, total 1598.00, confirmation | 1/1 | FR01, FR04, FR19 |
| UI-03 | Product 1001, quantity 2, save10, submit | Estimated and final total 898.20, confirmation | 1/1 | FR06, FR19 |
| UI-04 | Enter INVALID, quantity 2; inspect preview without submitting | Estimated total 998.00, no discount | 0/0 | FR07 |
| UI-05 | Enter quantity 0, then 11 in separate runs; attempt checkout | Quantity validation displayed, no confirmation or payment | 0/0 | FR02, FR12, FR19 |
| UI-06 | Enter 2.5 or clear quantity in separate runs; attempt checkout | Invalid quantity rejected, no confirmation or payment | 0/0 | FR02, FR12, FR19 |
| UI-07 | Configure stock 1, enter quantity 2, submit | Insufficient stock error, no confirmation | 1/0 | FR10, FR12, FR19 |
| UI-08 | Configure payment decline; submit valid checkout | Payment was declined, no confirmation | 1/1 | FR13, FR19 |
| UI-09 | Configure inventory HTTP 500; submit valid checkout | External service unavailable error, no confirmation | 1/0 | FR16, FR19 |
| UI-10 | Configure inventory delay 5 s; submit valid checkout | Pending submission state while waiting, then external service timeout error, no confirmation | 1/0 | FR17, FR19 |
| UI-11 | Configure payment malformed JSON; submit valid checkout | Invalid external API response error, no confirmation | 1/1 | FR18, FR19 |

For invalid inputs, assert the user-visible validation and no successful order. Zero outgoing dependency requests alone does not prove that the browser never contacted the backend; observe checkout network traffic separately if asserting frontend-only rejection. Assert monetary values while tolerating harmless locale-specific formatting. For UI-10, allow enough time for the configured backend timeout and UI rendering.

### Browser framework comparison

UI-01, UI-07, UI-08 and UI-10 were implemented in both Playwright and Selenium.

They cover successful checkout, business-rule failure before payment, business-rule failure at payment, and asynchronous technical failure.

The complete Playwright suite contains 13 test cases, while the Selenium suite contains four comparable test cases.

Both frameworks were evaluated using the same application, mock scenarios, test inputs and Google Chrome browser in headless mode.

The experimental method, measured execution times and qualitative findings are documented in [Evaluation](evaluation.md).

Keep the application, mock behavior, test inputs, browser engine/version where feasible, and expected assertions equivalent. Record runtime versions, browser mode (headless/headed) and test environment. Compare:

- Setup and dependency management.
- Locator strategy and Page Object structure.
- Waiting and synchronization mechanisms.
- Mock setup/request verification (shared design, not an intrinsic advantage of either browser tool).
- Diagnostics, debugging and maintainability.
- Repeatability and execution duration, if actually measured under comparable conditions.

A small sample of successful runs does not establish that one framework is universally faster, more reliable or preferable. Describe observations as limited to this application and experiment.

## 9. HTTP mock investigation

The earlier manual WireMock and Postman exercises provide a separate investigation of request matching and dependency control. Reuse the same contract, amounts and currency when comparing mock tools.

| ID | Investigation | Expected observation / criterion |
|---|---|---|
| MOCK-01 | Correct HTTP method/path/body | Configured success response returned |
| MOCK-02 | Incorrect amount | A strict mapping must not incorrectly match |
| MOCK-03 | Incorrect currency | A strict mapping must not incorrectly match |
| MOCK-04 | Missing currency | A strict mapping must not incorrectly match |
| MOCK-05 | Disable body matching | Observe which example/mapping matches; do not assume selection is deterministic across tools |
| MOCK-06 | Numeric formatting (equivalent JSON numbers) | Record whether equivalent values match |
| MOCK-07 | Reordered JSON properties | Record whether structurally equivalent objects match |
| MOCK-08 | Error and delayed responses | Demonstrate controlled failure and timeout behavior |
| MOCK-09 | Request verification | Verify calls and absence of payment after validation/inventory failure |
| MOCK-10 | Request containing configured declined-payment amount | Configured payment-declined response returned |

Postman observations reported during manual testing: correct request 200 Approved; incorrect amount, incorrect currency and missing currency each 404 Not Found; matching disabled 200 Invalid Json; amount 200.00 matched a configured Declined example; reordered properties and equivalent numeric formatting each returned 200 Approved. These observations refer to that mock configuration, not universal Postman semantics. A 404 from an unmatched external mock is different from the application's PRODUCT_NOT_FOUND result.

The strict mock investigation tests mock behavior, whereas the application's API/UI tests check checkout behavior. Both support the synopsis but answer different questions.

The Postman request matching experiments and application integration results are documented in [HTTP API Mocking Evaluation](http-mocking-evaluation.md).

## 10. Requirements traceability

| Requirement | Designed test evidence |
|---|---|
| FR01 | API-P02–P03, UI-02 |
| FR02 | API-Q01–Q11, UI-05–UI-06 |
| FR03 | API-P01 |
| FR04 | API-Q03–Q07, API-P03, UI-01–UI-02 |
| FR05 | API-D01, UNIT-R01, UI-01 |
| FR06 | API-D02–D03, UI-03 |
| FR07 | API-Q04, API-D04–D06, UI-04 |
| FR08 | UNIT-R01 |
| FR09 | API-Q04, API-P03, API-S01–S03, UI-01 |
| FR10 | API-S01–S03, API-F07, UI-07 |
| FR11 | Payment request assertions in all success cases; UNIT-R01, UI-01 |
| FR12 | API-Q01–Q02, Q08–Q11, API-P01, API-S01, API-F01/F03/F05/F07, API-V01–V03; UI-05–UI-07 |
| FR13 | API-F08, UI-08 |
| FR14 | Decision table R1–R7, including API-Q04, API-F08 and API-V05 |
| FR15 | Successful API/UI assertions (especially API-Q04, UI-01) and API-V05 |
| FR16 | API-F01–F02, UI-09 |
| FR17 | API-F03–F04, UI-10 |
| FR18 | API-F05–F06, API-V01–V05, UI-11 |
| FR19 | UI-01–UI-11 |
| TR01 | Configuration review and alternate mock URL smoke test |
| TR02 | Configuration review and timeout experiment; optionally repeat with an alternate positive configured timeout |
| TR03 | DI registration and interface code review; isolated UNIT-R01 |
| TR04 | Review controller, CheckoutService and HTTP clients for responsibility separation |
| TR05 | Application-controlled checkout error responses shall contain stable, machine-readable error codes. |
| TR06 | Successful execution of the automated API integration and UI test suites |

The traceability table documents the relationship between functional and technical requirements and the test cases derived during test design.

Test case identifiers are documentation references and are not necessarily embedded in the automated test source code. The implemented tests use descriptive method names and parameterized test data.

The table represents requirements-based test design rather than an automated mapping between requirements and test methods or measured code coverage.

TR03 and TR04 are architectural properties best assessed through code review rather than inferred solely from passing automated tests.

## 11. Implementation and execution results

### Implementation

The automated test suites were implemented using xUnit, WebApplicationFactory, Moq, WireMock.Net, Playwright and Selenium.

The test cases were derived from the functional requirements using equivalence class testing, boundary value testing and decision table-based testing.

Reusable HTTP mock scenarios and Page Objects were introduced to reduce duplication and separate test scenarios from technical test infrastructure.

### Execution results

| Test suite | Test cases | Passed | Failed |
|---|---:|---:|---:|
| Focused service unit test | 1 | 1 | 0 |
| API integration tests | 36 | 36 | 0 |
| Playwright E2E tests | 13 | 13 | 0 |
| Selenium E2E tests | 4 | 4 | 0 |
| Total | 54 | 54 | 0 |

All 54 automated test cases passed during project development and verification.

Some test case IDs represent multiple parameterized inputs, and the four Selenium scenarios repeat selected Playwright scenarios for comparison purposes.

### Browser framework comparison

Four equivalent scenarios were selected for the comparison between Playwright and Selenium:

- UI-01: Successful checkout.
- UI-07: Insufficient stock.
- UI-08: Declined payment.
- UI-10: Inventory API timeout.

Five measured runs were conducted for each framework, resulting in 20 successful measured test executions per framework.

| Framework | Mean execution time |
|---|---:|
| Playwright | 8.42 seconds |
| Selenium | 12.35 seconds |

The detailed experimental method, results and limitations are documented in [Evaluation](evaluation.md).

### Manual HTTP mock investigation

The manual Postman experiments and application integration tests were conducted separately from the automated test suites.

These investigated request body matching, response selection, external service substitution and outgoing request verification.

The results are documented in [HTTP API Mocking Evaluation](http-mocking-evaluation.md).

### Interpretation

The execution results demonstrate that the automated test suites successfully verified the selected functional behaviors under the configured test conditions.

Passing all implemented tests does not establish that the application is defect-free or that all possible execution paths have been tested.

No formal statement, branch or mutation coverage measurements were conducted as part of this investigation.

## 12. Connection to the curriculum

- Week 35: test levels and test types; the distinction between unit, integration, API, functional and end-to-end tests.
- Week 36: test automation pyramid, repeatability, agile feedback and data-driven xUnit tests.
- Week 37: design for testability, dependency injection, mocking and strong independent assertions.
- Week 41: equivalence classes, boundary values and decision tables derived from the requirements.
- Week 43: automated API testing, Postman mock servers and programmatic HTTP mocking.
- Week 44: Selenium, Page Objects and UI-driven end-to-end testing.
- Week 48: controlled integration tests and isolation of external dependencies.

The project emphasizes HTTP mocking and UI automation. The other techniques support systematic scenario selection and the quality of the automated tests rather than becoming separate research projects.
