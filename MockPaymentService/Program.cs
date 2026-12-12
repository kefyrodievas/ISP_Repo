var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();

var app = builder.Build();
app.MapOpenApi();

// Apmokėjimų sąsaja -> Mokėjimų sistema
app.MapPost("/api/payments", (PaymentRequest request) =>
{
    return Results.Ok(new PaymentResponse(true, "Mokėjimas patvirtintas."));
})
.WithName("ProcessMockPayment")
.WithSummary("Accept a mock payment request")
.WithDescription("Consumes a payment message without storing or validating it and always returns approval.")
.Produces<PaymentResponse>()
.Produces<PaymentResponse>(StatusCodes.Status400BadRequest);

app.Run();

public sealed record PaymentRequest(
    string OrderId,
    decimal Amount,
    string Bank,
    string FirstName,
    string LastName,
    string Email);

public sealed record PaymentResponse(bool Success, string Message);
