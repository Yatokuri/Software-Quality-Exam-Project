# Software Quality Exam Project

## Project overview

This project was developed for the Software Quality exam to investigate two main topics:

- HTTP API mocking using WireMock.Net and Postman.
- Automated end-to-end testing using Playwright and Selenium.

The application simulates a checkout process in which a customer selects a product, specifies a quantity, optionally enters a discount code and submits an order.

The backend communicates with two simulated external HTTP APIs responsible for inventory management and payment processing.

The application is intended for educational purposes and does not implement real payments, persistent orders, authentication or inventory reservation.

## Architecture

The application consists of the following components:

| Component | Responsibility |
|---|---|
| Checkout.Web | React frontend |
| Checkout.Api | ASP.NET Core Web API and checkout business logic |
| Inventory API | Simulated external inventory service |
| Payment API | Simulated external payment service |
| Checkout.TestSupport | Shared automated testing infrastructure |

The backend uses dependency injection and interfaces to separate business logic from external HTTP client implementations.

The external dependencies are simulated through HTTP mock servers, allowing successful responses and failure conditions to be reproduced in a controlled environment.

## Technologies

- .NET 10 and ASP.NET Core Web API
- React, TypeScript and Vite
- xUnit
- Moq
- WireMock.Net
- Postman
- Playwright
- Selenium
- PowerShell

## Repository structure

```text
Software-Quality-Exam-Project/
├── docs/
│   ├── Requirements.md
│   ├── evaluation.md
│   ├── http-mocking-evaluation.md
│   └── test-case-design.md
├── mocks/
│   ├── Checkout.MockApis/
│   └── Postman/
├── scripts/
│   └── compare-ui-tests.ps1
├── src/
│   ├── Checkout.Api/
│   └── Checkout.Web/
├── tests/
│   ├── Checkout.Api.Tests/
│   ├── Checkout.Playwright.Tests/
│   ├── Checkout.Selenium.Tests/
│   └── Checkout.TestSupport/
├── Checkout.sln
└── README.md
```

## Prerequisites

- .NET 10 SDK
- Node.js (developed using version 20.19.0)
- npm
- Git
- PowerShell 7 (`pwsh`)
- Google Chrome for reproducing the browser framework comparison
- Postman for reproducing the Postman mock server experiments

An internet connection may be required during initial dependency installation and browser driver provisioning.

The following commands are intended for Windows PowerShell or PowerShell 7 and should be executed from the repository root unless otherwise specified.

## Installation

Clone the repository:

```powershell
git clone https://github.com/Yatokuri/Software-Quality-Exam-Project.git
cd Software-Quality-Exam-Project
```

Restore and build the .NET solution:

```powershell
dotnet restore Checkout.sln
dotnet build Checkout.sln
```

Install the frontend dependencies:

```powershell
cd src/Checkout.Web
npm ci
cd ../..
```

Install the Chromium browser required for the default Playwright configuration:

```powershell
pwsh tests/Checkout.Playwright.Tests/bin/Debug/net10.0/playwright.ps1 install chromium
```

Selenium uses Selenium Manager to provision the required browser driver.

## Running the application

### Backend

Start the backend in a separate terminal:

```powershell
dotnet run --project src/Checkout.Api/Checkout.Api.csproj --no-launch-profile -- --urls http://localhost:5000
```

The backend is available at:

http://localhost:5000

### Frontend

Start the frontend in another terminal:

```powershell
cd src/Checkout.Web
npm.cmd run dev -- --host localhost --port 5173 --strictPort
```

The frontend is available at:

http://localhost:5173

### Standalone mock APIs

For manual checkout testing, start the standalone WireMock application:

```powershell
dotnet run --project mocks/Checkout.MockApis/Checkout.MockApis.csproj
```

The default application configuration expects the external APIs at:

| Service | Base URL |
|---|---|
| Inventory API | http://localhost:9091/ |
| Payment API | http://localhost:9092/ |

External API base URLs and timeouts are configurable in the backend's application settings.

Both external APIs have a default configured timeout of three seconds.

**Important:** Stop the standalone mock application before executing the automated UI tests, as the tests manage their own mock servers.

## Postman mock server investigation

The repository includes four Postman collections:

- [External APIs](mocks/Postman/Checkout.ExternalAPIs.postman_collection.json)
- [Successful checkout](mocks/Postman/Checkout.Success.postman_collection.json)
- [Insufficient stock](mocks/Postman/Checkout.InsufficientStock.postman_collection.json)
- [Strict request matching](mocks/Postman/Checkout.StrictMatching.postman_collection.json)

The collections can be imported into Postman using its import functionality.

To reproduce the hosted mock server experiments, configure the relevant Postman mock servers using the imported collections and use their assigned mock server URLs.

The backend's external API base URLs can be modified without changing its source code.

The investigation includes successful responses, insufficient inventory and request body matching.

## Automated testing

The project contains 54 automated test cases.

| Test type | Tools | Test cases |
|---|---|---:|
| Unit testing | xUnit and Moq | 1 |
| API integration testing | xUnit, WebApplicationFactory and WireMock.Net | 36 |
| End-to-end testing | Playwright and WireMock.Net | 13 |
| End-to-end testing | Selenium and WireMock.Net | 4 |
| **Total** | | **54** |

### Backend tests

```powershell
dotnet test tests/Checkout.Api.Tests/Checkout.Api.Tests.csproj
```

The backend test project contains both unit tests and API integration tests.

The API integration tests use WebApplicationFactory and isolated WireMock servers. The frontend and standalone backend do not need to be running.

### Playwright end-to-end tests

Ensure the frontend and backend are running on their configured ports.

```powershell
dotnet test tests/Checkout.Playwright.Tests/Checkout.Playwright.Tests.csproj
```

### Selenium end-to-end tests

Ensure the frontend and backend are running on their configured ports.

```powershell
dotnet test tests/Checkout.Selenium.Tests/Checkout.Selenium.Tests.csproj
```

Both UI test projects create and configure their own WireMock servers through the shared Checkout.TestSupport project.

**The Playwright and Selenium test projects must be executed separately because they use the same fixed mock server ports. Do not execute both projects concurrently or run the standalone mock APIs alongside them.**

## Test design

The automated test scenarios were derived from the functional requirements using specification-based testing techniques, including:

- Equivalence class testing.
- Boundary value testing.
- Decision table-based testing.

The browser tests use the Page Object Model to separate browser interaction logic from test scenarios and assertions.

The tests cover successful checkouts, discount calculations, input validation and external API failure conditions.

## Demonstration mode

The browser tests run in headless mode by default.

To enable visible browser execution:

```powershell
$env:CHECKOUT_UI_DEMO = "1"
```

Run the desired UI test project.

Playwright additionally introduces a short delay between browser operations in demonstration mode.

Disable demonstration mode afterwards:

```powershell
Remove-Item Env:CHECKOUT_UI_DEMO
```

## Playwright tracing

Optional tracing can be enabled using:

```powershell
$env:CHECKOUT_UI_TRACE = "1"
```

Run the Playwright tests:

```powershell
dotnet test tests/Checkout.Playwright.Tests/Checkout.Playwright.Tests.csproj
```

Trace files are generated in:

```text
tests/Checkout.Playwright.Tests/bin/Debug/net10.0/TestResults/Playwright/
```

The trace files can be inspected with the [Playwright Trace Viewer](https://trace.playwright.dev/).

Tracing provides information about browser actions, screenshots, DOM snapshots and browser network activity.

Disable tracing afterwards:

```powershell
Remove-Item Env:CHECKOUT_UI_TRACE
```

## Playwright and Selenium comparison

Four equivalent test scenarios were implemented in both frameworks:

| Test case | Scenario |
|---|---|
| UI-01 | Successful checkout |
| UI-07 | Insufficient inventory |
| UI-08 | Declined payment |
| UI-10 | Inventory API timeout |

The comparison tests are identified through the xUnit category `BrowserComparison`.

To execute only the comparison scenarios:

```powershell
dotnet test tests/Checkout.Playwright.Tests/Checkout.Playwright.Tests.csproj --filter "Category=BrowserComparison"
```

```powershell
dotnet test tests/Checkout.Selenium.Tests/Checkout.Selenium.Tests.csproj --filter "Category=BrowserComparison"
```

### Reproducing the benchmark

Ensure the frontend and backend are running and the standalone mock application is stopped.

Disable demonstration mode and tracing:

```powershell
Remove-Item Env:CHECKOUT_UI_DEMO -ErrorAction SilentlyContinue
Remove-Item Env:CHECKOUT_UI_TRACE -ErrorAction SilentlyContinue
```

Configure Playwright to use the installed Google Chrome browser:

```powershell
$env:CHECKOUT_PLAYWRIGHT_CHANNEL = "chrome"
```

Build the solution and execute each comparison suite once before starting the measurements.

Run the comparison script:

```powershell
pwsh -NoProfile -File scripts/compare-ui-tests.ps1
```

The script executes five measured runs for each framework, alternates their execution order and exports the results as CSV and TRX files.

The generated benchmark results are stored under:

```text
tests/Checkout.Playwright.Tests/bin/ComparisonResults/
```

### Benchmark results

| Measurement | Playwright | Selenium |
|---|---:|---:|
| Mean wall-clock execution time | 8.42 s | 12.35 s |
| Minimum | 8.35 s | 11.98 s |
| Maximum | 8.52 s | 13.41 s |
| Successful test executions | 20/20 | 20/20 |

Playwright achieved approximately 31.8% lower mean execution time under the experimental conditions.

These results represent the selected scenarios and experimental environment and should not be interpreted as a universal performance comparison.

## Documentation

- [Functional and technical requirements](docs/Requirements.md)
- [Test case design](docs/test-case-design.md)
- [HTTP API mocking evaluation](docs/http-mocking-evaluation.md)
- [Project evaluation and benchmark results](docs/evaluation.md)

## Limitations

- External inventory and payment services are simulated.
- No real payments or persistent orders are created.
- Mock configurations do not guarantee compatibility with real external services.
- The automated UI tests share fixed mock server ports and must run separately.
- The frontend and backend must be running before executing the UI tests.
- The performance comparison is limited to one application, four representative test scenarios and five measured runs per framework.
- The project focuses on functional behavior rather than comprehensive security, accessibility or load testing.

## Purpose

The project demonstrates how HTTP API mocking and automated end-to-end testing can be combined to create controllable, repeatable and isolated test scenarios for a web application with external dependencies.

It also provides a practical foundation for comparing different mocking and browser automation approaches in the context of software quality.