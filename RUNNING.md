# Run the portfolio

Install the .NET 10 SDK and Python 3.10 or newer. From the repository root, run

```sh
dotnet build payment-event-inbox
dotnet build crm-access
python verify.py
```

The first build restores the SQLite provider from NuGet. Python uses only the standard library. The checks start four short-lived Kestrel processes on random loopback ports and store test data in a temporary directory. Use Python without optimization so assertions remain enabled.

Expected results

```text
PASS  validation, concurrent retries, conflict, persistence and single outbox row
PASS  anonymous requests, tenant isolation, ownership, manager scope and production guard
```

To explore a service manually, follow the [payment](./payment-event-inbox) or [CRM](./crm-access) walkthrough. Keep both demos on localhost. Use only synthetic data.
