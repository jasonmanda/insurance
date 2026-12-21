# Insurance AI API

.NET 10 API using Microsoft Agent Framework, Gemini or Ollama, PostgreSQL and Keycloak.

## Contract sample database

The contract assistant reads from two relational tables:

- `insurance_products`: insurance product catalogue.
- `insurance_contracts`: policyholder, product, policy number, status, coverage dates, renewal amount and currency.

Apply the schema once to the database configured by `ConnectionStrings:InsuranceDb`:

```bash
psql "$INSURANCE_DB" -v ON_ERROR_STOP=1 -f Database/001_create_contract_schema.sql
```

The schema uses `gen_random_uuid()`, available in supported modern PostgreSQL versions.

### Development fake data

Fake data is enabled only in `appsettings.Development.json` and only when the application environment is `Development`. Set `Database:SeedFakeData` to `false` to disable it. The seeder is idempotent: product records are upserted and contract numbers are inserted only once.

Three sample Keycloak subject IDs are seeded:

| Sample user | Keycloak `sub` |
| --- | --- |
| User 1 | `11111111-1111-4111-8111-111111111111` |
| User 2 | `22222222-2222-4222-8222-222222222222` |
| User 3 | `33333333-3333-4333-8333-333333333333` |

For local testing, configure a Keycloak test identity whose `sub` matches one of these UUIDs. The API scopes every contract query to the authenticated user's subject; a user cannot retrieve another sample user's contracts by changing the contract identifier.

The fixtures contain four products and nine contracts. They are synthetic and must never be used as production insurance data.

## Contract assistant tools

- `GetMyActiveContractsAsync`: returns active, non-expired contracts for the authenticated user.
- `GetNextRenewalAmountAsync`: returns the renewal amount only when the requested active contract belongs to the authenticated user. The identifier may be the contract UUID or contract number.

