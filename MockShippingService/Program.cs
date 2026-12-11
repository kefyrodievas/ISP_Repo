
using System.Collections.Concurrent;
using System.Net.Http.Json;
using MockShippingService.Models;

if (args.Contains("--server", StringComparer.OrdinalIgnoreCase))
{
    await RunServer(args);
    return;
}

const string apiUrl = "http://localhost:5197/api/orders/shipping/status";
const string apiKey = "mock-shipping-secret";

using var httpClient = new HttpClient();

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
        Timestamp = DateTimeOffset.UtcNow
    };

    try
    {
        Console.WriteLine();
        Console.WriteLine("Siunčiamas pranešimas...");

        using HttpResponseMessage response =
            await SendNotificationAsync(httpClient, apiUrl, apiKey, notification);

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

    var shipmentStates = new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    app.MapPost("/api/shipments", (CreateShipmentRequest request) =>
    {
        string shipmentCode = $"SHIP-{request.OrderId.PadLeft(6, '0')}";
        shipmentStates[shipmentCode] = "Active";

        return Results.Ok(new CreateShipmentResponse(
            true,
            shipmentCode,
            "Siunta sukurta."));
    })
    .WithName("CreateShipment")
    .WithSummary("Create a shipment for an order")
    .Produces<CreateShipmentResponse>();

    app.MapPost("/api/shipments/cancel", (CancelShipmentRequest request) =>
    {
        var shipmentCode = request.ShipmentCode?.Trim();
        if (string.IsNullOrWhiteSpace(shipmentCode) ||
            !shipmentCode.StartsWith("SHIP-", StringComparison.OrdinalIgnoreCase) ||
            shipmentCode.Length <= 5 ||
            !shipmentCode.AsSpan(5).ToString().All(char.IsDigit))
        {
            return Results.NotFound(new CancelShipmentResponse(
                false,
                "Siunta nerasta."));
        }

        while (true)
        {
            if (!shipmentStates.TryGetValue(shipmentCode, out var currentState))
            {
                // Accept legacy mock shipments created before this server process started.
                if (shipmentStates.TryAdd(shipmentCode, "Active"))
                {
                    continue;
                }
                continue;
            }

            if (currentState != "Active")
            {
                return Results.Conflict(new CancelShipmentResponse(
                    false,
                    "Siuntos atšaukti nebegalima."));
            }

            if (shipmentStates.TryUpdate(shipmentCode, "Cancelled", currentState))
            {
                return Results.Ok(new CancelShipmentResponse(
                    true,
                    "Siunta atšaukta."));
            }
        }
    })
    .WithName("CancelShipment")
    .WithSummary("Cancel an existing shipment")
    .Produces<CancelShipmentResponse>()
    .Produces<CancelShipmentResponse>(StatusCodes.Status404NotFound)
    .Produces<CancelShipmentResponse>(StatusCodes.Status409Conflict);

    await app.RunAsync();
}

static async Task<HttpResponseMessage> SendNotificationAsync(
    HttpClient httpClient,
    string apiUrl,
    string apiKey,
    ShippingStatusNotification notification)
{
    using var request = new HttpRequestMessage(HttpMethod.Post, apiUrl);
    request.Headers.Add("X-Api-Key", apiKey);
    request.Content = JsonContent.Create(notification);
    return await httpClient.SendAsync(request);
}
