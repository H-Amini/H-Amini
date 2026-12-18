# Payment event inbox

A provider times out after sending a callback. It retries before the first request finishes. The API must distinguish a replay from a conflicting payment and leave one durable event for downstream work.

```mermaid
flowchart LR
    A[POST /events] --> B{Insert event ID}
    B -->|New| C[Write outbox row]
    C --> D[Commit both writes]
    D --> E[201 Created]
    B -->|Duplicate| F{Same amount and currency?}
    F -->|Yes| G[200 OK]
    F -->|No| H[409 Conflict]
```

## Try it

From the repository root, run `dotnet run --project payment-event-inbox -- --urls http://127.0.0.1:5081`. Open [requests.http](requests.http) in an HTTP client or run this twice in a shell with curl.

```sh
curl -i http://127.0.0.1:5081/events -H 'Content-Type: application/json' -d '{"eventId":"301fed7b-25a7-40aa-b9f1-4c326fb4c382","amountMinor":1250,"currency":"USD"}'
curl http://127.0.0.1:5081/outbox
```

Change 1250 to 1251 and reuse the same ID. The conflict leaves the original payment intact. Amounts are integer cents in USD or EUR. Nonpositive amounts and empty event IDs fail validation.

## Design choices

[Ledger.cs](Ledger.cs) uses a unique event ID and a single SQLite write transaction. The outbox insert and payment insert succeed or roll back together. A retry with identical fields returns the original data. The [integration test](../verify.py) races 12 requests, then restarts the service against the same database.

One SQLite writer serializes writes. That keeps this small example easy to inspect, at the cost of write throughput. The example assumes a single provider with stable event IDs. Different event IDs for the same underlying payment would require a business key.

The outbox endpoint shows the first 100 rows for inspection. This demo stops at durable recording. There is no real money movement, provider signature validation, broker connection or background publisher. A separate relay would need confirmation from the broker before marking a row delivered, and consumers would still need to tolerate redelivery.
