using WireMock.Server;

namespace Checkout.MockApis.Diagnostics;

public static class RequestLogger
{
    public static void Print(string serverName, WireMockServer server)
    {
        var entries = server.LogEntries.ToList();

        Console.WriteLine();
        Console.WriteLine($"--- {serverName} ---");
        Console.WriteLine($"Total requests: {entries.Count}");
        Console.WriteLine();

        if (entries.Count == 0)
        {
            Console.WriteLine("No requests recorded.");
            return;
        }

        foreach (var entry in entries)
        {
            Console.WriteLine(
                $"{entry.RequestMessage?.Method} " +
                $"{entry.RequestMessage?.Path}");

            if (!string.IsNullOrWhiteSpace(
                entry.RequestMessage?.Body))
            {
                Console.WriteLine(
                    $"Body: {entry.RequestMessage.Body}");
            }

            Console.WriteLine(
                $"Response status: " +
                $"{entry.ResponseMessage?.StatusCode}");

            Console.WriteLine();
        }
    }
}