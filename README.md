# Hossein Amini

**.NET Backend Developer** · [LinkedIn](https://www.linkedin.com/in/hossein-amini76/) · [Email](mailto:hoseinamini717@gmail.com)

I build backend services in C# for identity, customer management and payments. I work on OAuth and OpenID Connect flows with IdentityServer4 and OpenIddict, CRM APIs with ASP.NET Core and ABP Framework, and event delivery with RabbitMQ.

### Selected projects

These two independent .NET 10 examples use synthetic data. Each starts with a failure case you can reproduce locally.

| Project | Engineering question | Implementation |
| --- | --- | --- |
| [Payment event inbox](https://github.com/H-Amini/H-Amini/tree/main/payment-event-inbox) | What happens if a payment callback arrives 12 times at once? | SQLite, idempotency and a transactional outbox |
| [CRM access control](https://github.com/H-Amini/H-Amini/tree/main/crm-access) | Can two tenants safely reuse the same employee ID? | ASP.NET Core resource authorization, claims and tenant isolation |

[Run locally](https://github.com/H-Amini/H-Amini/blob/main/RUNNING.md) · [Read the HTTP tests](https://github.com/H-Amini/H-Amini/blob/main/verify.py) · [View CI results](https://github.com/H-Amini/H-Amini/actions)

### What I troubleshoot

- **Identity** — Client configuration, access scopes and token flows.
- **Service integration** — Message delivery failures and connectivity between services.
- **Data and deployment** — SQL Server performance, audit log storage and IIS configuration.
