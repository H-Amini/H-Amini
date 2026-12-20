# CRM Access Control

A small .NET 10 example that shows how to enforce **tenant-aware authorization** in a CRM-style API.

## The problem

Two sales teams both have an agent named "Alex".  
If you only check ownership (e.g., "is this Alex's contact?"), one tenant can accidentally access another tenant's data when IDs or names collide.

This example applies the **tenant boundary first**, then checks ownership/manager permissions.

## What this example shows

- **Tenant isolation:** never treat the same entity ID as globally safe across tenants.
- **Resource-based authorization:** make access decisions on the actual resource (contact), not just the route.
- **Consistent 404 behavior:** authenticated users get the same `404` for "does not exist" and "not allowed" (to avoid leaking data).
- **Least-privilege API responses:** only expose the fields needed (`id`, `companyName`).

## Run locally

From the repository root:

```sh
dotnet run --project crm-access -- --environment Development --urls http://127.0.0.1:5082
```

Try the [HTTP requests](requests.http) or use curl:

```sh
curl -i http://127.0.0.1:5082/contacts -H "X-Demo-User: north-manager"
curl -i http://127.0.0.1:5082/contacts/3 -H "X-Demo-User: north-manager"
```

## Access matrix (demo fixtures)

| Development fixture | List result | Contact 1 | Contact 2 | Contact 3 |
| --- | --- | --- | --- | --- |
| `north-agent` | 1 | 200 | 404 | 404 |
| `north-manager` | 1, 2 | 200 | 200 | 404 |
| `south-agent` | 3 | 404 | 404 | 200 |
| Missing / unknown | 401 | 401 | 401 | 401 |

This makes the tenant boundary visible: `north-manager` cannot access contact `3` (south tenant), even though it exists.

## Why both routes use the same rule

- [ReadContact.cs](ReadContact.cs) makes the authorization decision on the resource itself.
- Both the **list** and **detail** endpoints use the same decision logic.
- An authenticated caller gets the same `404` for a missing contact and an inaccessible contact.
- The response only exposes `contact ID` and `company name`.

## Demo identity (for local learning only)

- [DemoIdentity.cs](DemoIdentity.cs) maps three fixed fixture names to synthetic claims in `Development`.
- Anyone on the demo endpoint can select a fixture (development convenience only).
- Outside `Development`, the handler returns no identity.
- The [tests](../verify.py) verify this guard and the access matrix.

## Production notes

For a real service, replace fixtures with a trusted identity provider and:

- enforce tenant filtering in database queries **before** pagination,
- keep resource checks for individual records,
- avoid leaking existence of cross-tenant resources,
- log authorization decisions/audit events where appropriate.

The in-memory list in this demo is intentionally small so the behavior is easy to inspect.
