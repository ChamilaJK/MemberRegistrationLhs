# Member Registration Azure Function

This solution demonstrates an Azure Functions HTTP integration layer between CRM
registration JSON and a legacy membership system's JSON contract.

## Run locally

1. Start Azure Functions Core Tools from this folder:
   `cd MemberRegistrationExercise/FunctionApp`
2. Run:
   `func start`
3. Send the request in `MemberRegistration.http`, or use:

```bash
curl -X POST "http://localhost:7071/api/registrations/translate" ^
  -H "Content-Type: application/json" ^
  -d "{\"firstName\":\"Alex\",\"lastName\":\"Nguyen\",\"dateOfBirth\":\"1990-04-12\",\"email\":\"alex.nguyen@example.com\",\"membershipType\":\"Single\",\"registeredAt\":\"2026-06-01T09:00:00Z\"}"
```

## Run automated tests

From `MemberRegistrationExercise`:

```bash
dotnet test
```

## Real outbound integration

The current endpoint returns the legacy payload; it does not call a live legacy API.
A production implementation should:

- Store the legacy API base URL in Azure App Configuration or Function App settings.
- Store credentials or API keys in Azure Key Vault and access them through managed identity.
- Require Azure AD or API-level authentication where appropriate.
- Use `HttpClient` with a finite timeout and retry transient HTTP/network failures.
- Use an exponential retry policy with jitter and a retry limit.
- Record correlation and request identifiers in Application Insights.
- Do not log membership or personal data unnecessarily.
- Use a circuit breaker for prolonged upstream failures.
