
using MockShippingService.Models;
using MockShippingService.Services;

if (args.Contains("--server", StringComparer.OrdinalIgnoreCase))
{
    await RunServer(args);
    return;
}

const string apiUrl = "http://localhost:5197/api/orders/shipping/status";
const string apiKey = "mock-shipping-secret";

using var httpClient = new HttpClient();

var shippingService = new ShippingNotificationService(
    httpClient,
    apiUrl,
    apiKey
);

while (true)
{
    Console.WriteLine();
    Console.WriteLine("========== MOCK SHIPPING SERVICE ==========");
    Console.WriteLine("1. Pristatyti siuntą");
    Console.WriteLine("2. Atšaukti siuntą");
    Console.WriteLine("0. Išeiti");
    Console.Write("Pasirinkimas: ");

    string? choice = Console.ReadLine();

    if (choice == "0")
    {
        break;
    }

    string? status = choice switch
    {
        "1" => "Delivered",
        "2" => "Cancelled",
        _ => null
    };

    if (status == null)
    {
        Console.WriteLine("Neteisingas pasirinkimas.");
        continue;
    }

    Console.Write("Siuntos kodas: ");
    string? shipmentCode = Console.ReadLine();

    if (string.IsNullOrWhiteSpace(shipmentCode))
    {
        Console.WriteLine("Siuntos kodas negali būti tuščias.");
        continue;
    }

    var notification = new ShippingStatusNotification
    {
        EventId = Guid.NewGuid().ToString(),
        ShipmentCode = shipmentCode.Trim(),
        Status = status,
        Timestamp = DateTime.UtcNow
    };

    try
    {
        Console.WriteLine();
        Console.WriteLine("Siunčiamas pranešimas...");

        using HttpResponseMessage response =
            await shippingService.SendNotification(notification);

        Console.WriteLine(
            $"Galutinis URL: {response.RequestMessage?.RequestUri}"
        );

        string responseContent =
            await response.Content.ReadAsStringAsync();

        Console.WriteLine(
            $"HTTP atsakymas: {(int)response.StatusCode} {response.StatusCode}"
        );

        Console.WriteLine(responseContent);
    }
    catch (HttpRequestException exception)
    {
        Console.WriteLine("Nepavyko susisiekti su PC Builder API.");
        Console.WriteLine(exception.Message);
    }
}

static async Task RunServer(string[] args)
{
    var serverArgs = args
        .Where(argument => !string.Equals(argument, "--server", StringComparison.OrdinalIgnoreCase))
        .ToArray();
    var builder = WebApplication.CreateBuilder(serverArgs);
    builder.Services.AddOpenApi();
    var app = builder.Build();

    app.MapOpenApi();

    app.MapPost("/api/shipments", (CreateShipmentRequest request) =>
    {
        string shipmentCode = $"SHIP-{request.OrderId.PadLeft(6, '0')}";

        return Results.Ok(new CreateShipmentResponse(
            true,
            shipmentCode,
            "Shipment ordered."));
    })
    .WithName("CreateShipment")
    .WithSummary("Create a shipment for an order")
    .Produces<CreateShipmentResponse>();

    await app.RunAsync();
}
