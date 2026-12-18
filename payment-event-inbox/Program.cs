using Microsoft.Data.Sqlite;

SQLitePCL.Batteries_V2.Init();
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var ledger = new Ledger(builder.Configuration["InboxDb"] ?? "inbox.db");
ledger.Initialize();

app.MapPost("/events", (Payment payment) =>
{
    if (!payment.IsValid)
        return Results.Problem(statusCode: 400, title: "Expected a non-empty event UUID, a positive amount in minor units and a supported currency.");

    var result = ledger.Record(payment);
    return result switch
    {
        Outcome.Accepted => Results.Created($"/events/{payment.EventId}", payment),
        Outcome.Replay => Results.Ok(payment),
        _ => Results.Problem(statusCode: 409, title: "Event ID already used with different payment details.")
    };
});

app.MapGet("/events/{id:guid}", (Guid id) =>
    ledger.Find(id) is { } row ? Results.Ok(row) : Results.NotFound());

app.MapGet("/outbox", () => ledger.Pending());
app.Run();

public sealed record Payment(Guid EventId, long AmountMinor, string Currency)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsValid => EventId != Guid.Empty && AmountMinor > 0 && Currency is "USD" or "EUR";
}
