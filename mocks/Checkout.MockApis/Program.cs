using Checkout.MockApis.Diagnostics;
using Checkout.MockApis.Scenarios;
using Checkout.MockApis.Servers;

using var inventory = new InventoryMockServer();
using var payment = new PaymentMockServer();

var configurator = new ScenarioConfigurator(
    inventory,
    payment);

var currentScenario = MockScenario.Success;

configurator.Configure(currentScenario);

var scenarios = Enum.GetValues<MockScenario>();

while (true)
{
    Console.Clear();

    Console.WriteLine("====================================");
    Console.WriteLine("       Checkout Mock APIs");
    Console.WriteLine("====================================");
    Console.WriteLine();

    Console.WriteLine("Inventory API: http://localhost:9091");
    Console.WriteLine("Payment API:   http://localhost:9092");

    Console.WriteLine();
    Console.WriteLine($"Current scenario: {currentScenario}");

    Console.WriteLine(
        $"Inventory requests: {inventory.GetTotalRequestCount()}");

    Console.WriteLine(
        $"Payment requests: {payment.GetTotalRequestCount()}");

    Console.WriteLine();
    Console.WriteLine("Select a scenario:");
    Console.WriteLine();

    for (int i = 0; i < scenarios.Length; i++)
    {
        Console.WriteLine($"{i + 1}. {scenarios[i]}");
    }

    Console.WriteLine();
    Console.WriteLine("L. View request logs");
    Console.WriteLine("R. Reset current scenario");
    Console.WriteLine("0. Exit");
    Console.WriteLine();

    Console.Write("Selection: ");

    var input = Console.ReadLine()?.Trim();

    if (input is null || input == "0")
    {
        break;
    }

    if (input.Equals(
        "L",
        StringComparison.OrdinalIgnoreCase))
    {
        Console.Clear();

        RequestLogger.Print(
            "Inventory API",
            inventory.Server);

        RequestLogger.Print(
            "Payment API",
            payment.Server);

        Console.WriteLine();
        Console.WriteLine("Press Enter to return.");
        Console.ReadLine();

        continue;
    }

    if (input.Equals(
        "R",
        StringComparison.OrdinalIgnoreCase))
    {
        configurator.Configure(currentScenario);
        continue;
    }

    if (int.TryParse(input, out int selection) &&
        selection >= 1 &&
        selection <= scenarios.Length)
    {
        currentScenario = scenarios[selection - 1];

        configurator.Configure(currentScenario);
    }
    else
    {
        Console.WriteLine("Invalid selection.");
        Console.WriteLine("Press Enter to continue.");
        Console.ReadLine();
    }
}