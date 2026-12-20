# Payment Event Inbox

A small .NET 10 example that shows how to handle **duplicate payment callbacks safely**.

## The problem

A payment provider sends a callback, times out, and retries the same request before the first one finishes.  
Your API must:

- accept the same event only once,
- return the original result for safe retries,
- reject a conflicting reuse of the same event ID,
- and make sure downstream work is recorded durably.

## What this example shows

- **Idempotency:** how to safely handle repeated requests with the same event ID.
- **Conflict detection:** when a reused ID carries different business data, return `409 Conflict`.
- **Transactional Outbox:** write the business record and the outgoing event together in one transaction.
- **Safe retry behavior:** retries should not create duplicate side effects.

## How it works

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

From the repository root, run:

```sh
dotnet run --project payment-event-inbox -- --urls http://127.0.0.1:5081
```

Send the same callback twice:

```sh
curl -i http://127.0.0.1:5081/events -H "Content-Type: application/json" -d "{\"eventId\":\"301fed7b-25a7-40aa-b9f1-4c326fb4c382\",\"amountMinor\":1250,\"currency\":\"USD\"}"
curl -i http://127.0.0.1:5081/events -H "Content-Type: application/json" -d "{\"eventId\":\"301fed7b-25a7-40aa-b9f1-4c326fb4c382\",\"amountMinor\":1250,\"currency\":\"USD\"}"
curl http://127.0.0.1:5081/outbox
```

Then try a conflicting reuse of the same event ID (different amount):

```sh
curl -i http://127.0.0.1:5081/events -H "Content-Type: application/json" -d "{\"eventId\":\"301fed7b-25a7-40aa-b9f1-4c326fb4c382\",\"amountMinor\":1251,\"currency\":\"USD\"}"
```

Expected behavior:
- First request: `201 Created`
- Same request again: `200 OK` (same original result)
- Same ID with different amount: `409 Conflict`
- Outbox contains one durable record for the accepted payment

## Design choices

- [Ledger.cs](Ledger.cs) uses a unique event ID and a single SQLite write transaction.
- The payment record and outbox row are committed together (or rolled back together).
- A retry with identical fields returns the original data.
- The [integration test](../verify.py) races 12 requests, then restarts the service against the same database to verify durability.

## Constraints / Notes

- Amounts are integer minor units (e.g., cents) in `USD` or `EUR`.
- Non-positive amounts and empty event IDs fail validation.
- One SQLite writer serializes writes (simple and inspectable, but limited write throughput).
- This demo assumes a single provider with stable event IDs. Real systems may need a business key strategy.
- The outbox endpoint shows the first 100 rows for inspection only.

## What this demo intentionally does NOT include

- Real money movement
- Provider signature validation
- Message broker publishing
- Background relay worker / delivery acknowledgements

In production, a relay would publish outbox rows and mark them delivered only after broker confirmation; consumers would still need to tolerate redelivery.
