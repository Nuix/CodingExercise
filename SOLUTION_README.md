# Investment Performance Web API: Solution

Two equivalent implementations of the [Investment Performance Web API](InvestmentPerformanceWebAPI.md) exercise, as requested by the team:

| | Folder | Stack | Port |
|---|---|---|---|
| Java | [`java-spring/`](java-spring) | Java 21, Spring Boot 3.5, Spring Data JPA, H2, Maven | 8080 |
| C# | [`dotnet/`](dotnet) | C# / ASP.NET Core on .NET 10 (LTS), EF Core, SQLite, xUnit | 5080 |

Both expose the **same API**, use the **same seed data**, and return **byte-identical JSON** for the same request (verified by running both side by side and diffing 15 requests). They use different ports, so both can run at once.

## Quick start

**Java** (needs JDK 21; Maven is not required, the wrapper is included)
```bash
cd java-spring
./mvnw test              # 43 tests
./mvnw spring-boot:run   # http://localhost:8080
```

**C#** (needs the .NET 10 SDK)
```bash
cd dotnet
dotnet test                                          # 47 tests
dotnet run --project InvestmentPerformance.Api       # http://localhost:5080
```

Then, for example (use port 5080 for the C# app):
```bash
curl http://localhost:8080/api/v1/users/1/investments
curl http://localhost:8080/api/v1/users/1/investments/1
```

## API

### List a user's current investments
`GET /api/v1/users/{userId}/investments`
```json
[{"id":1,"name":"ACME Corp"},{"id":2,"name":"Contoso 5% Corporate Bond"},{"id":3,"name":"Global Equity Index Fund"}]
```
A user with no investments gets `200` and `[]`.

### Get one investment's details
`GET /api/v1/users/{userId}/investments/{investmentId}`
```json
{"id":1,"name":"ACME Corp","shares":15,"costBasisPerShare":106.6667,"currentPrice":130.0000,"currentValue":1950.00,"term":"Long","totalGainLoss":350.00}
```

### Errors
Every failure has the same body, and the stack trace is never exposed:
```json
{"status":404,"title":"Not Found","detail":"Investment 1 was not found for user 2.","path":"/api/v1/users/2/investments/1","timestamp":"2026-12-03T15:06:54.650169Z"}
```

| Status | When |
|---|---|
| 400 | An id is not a positive whole number (`abc`, `0`, `-5`) |
| 404 | The investment does not exist, **belongs to another user**, or has been fully sold. Also unknown paths. |
| 405 | Any method other than GET |
| 503 | The current price for the security could not be retrieved |
| 500 | Anything unexpected (logged with the stack trace, generic message to the caller) |

Every response carries an `X-Request-Id` header. The same id appears on the server's log lines for that request.

## Business rules

| Field | Rule |
|---|---|
| `shares` | Sum of the shares over all purchases (fractional shares supported) |
| `costBasisPerShare` | Total paid ÷ shares. With several purchases this is the **weighted average**. |
| `currentPrice` | Current price of 1 share |
| `currentValue` | shares × current price |
| `totalGainLoss` | current value − total paid for all shares (negative for a loss) |
| `term` | `Long` if the earliest purchase is **more than one calendar year** ago, otherwise `Short` |

Details that matter:
- **Term boundary:** exactly one year is still `Short`; one year and a day is `Long`. It uses calendar arithmetic (purchase date + 1 year), not "365 days", so leap days are handled (29 Feb 2024 is treated as 28 Feb 2025).
- **Money is exact:** `BigDecimal` / `decimal`, never floating point.
- **Rounding** happens only at the output, half away from zero: money (value, gain/loss) to 2 decimals, per-share prices to 4. Shares are returned without trailing zeros.
- **Several purchases:** an investment is made of one or more purchases (lots). The exercise defines cost basis as the price at purchase, which only makes sense per purchase, so the weighted average is used when there are several.

## Seed data

Both apps start with the same in-memory data (today = 2026-12-03 in the expected values below; the tests fix the clock to that date).

| User | Id | Investment | Purchases | Price now | Result |
|---|---|---|---|---|---|
| 1 | 1 | ACME Corp (stock) | 10 @ 100.00 (2025-01-15), 5 @ 120.00 (2026-03-01) | 130.00 | 15 sh, basis 106.6667, value 1950.00, **Long**, +350.00 |
| 1 | 2 | Contoso 5% Corporate Bond | 20 @ 98.50 (2026-06-10) | 101.25 | basis 98.5000, value 2025.00, **Short**, +55.00 |
| 1 | 3 | Global Equity Index Fund (mutual fund) | 12.3456 @ 45.10 (2025-08-20) | 48.75 | value 601.85, **Long**, +45.06 |
| 1 | 4 | Legacy Holdings Inc | none left (fully sold) | n/a | not listed, details → **404** |
| 2 | 5 | Initech Inc | 8 @ 55.00 (2026-01-10) | 52.40 | value 419.20, **Short**, **−20.80** (a loss) |
| 2 | 6 | Delisted Corp | 5 @ 10.00 (2025-05-05) | none | details → **503** |

Handy checks: `/users/2/investments/1` → 404 (user 2 cannot see user 1's data); `/users/1/investments/4` → 404; `/users/2/investments/6` → 503; `/users/abc/investments` → 400.

> The "Term" in the live app depends on the real current date. The unit and API tests use a fixed clock, so they never drift.

## Design

Both implementations use the same layering, in each stack's idiom:

```
HTTP request
  → request logging  →  exception handling
  → Controller        (routing, input validation)
  → Service           (finds the investment, gets the price, applies the rules)
       ├→ Repository          (data access; always scoped by user id)
       ├→ PriceProvider       (interface; stub implementation)
       └→ PerformanceCalculator   (pure business logic, no framework code)
```

| Concern | Java / Spring Boot | C# / .NET |
|---|---|---|
| Controller | `@RestController` + Bean Validation (`@Positive`) | `[ApiController]` + `[Range]` |
| Errors | `@RestControllerAdvice` | exception-handling middleware + status-code pages |
| Persistence | Spring Data JPA, H2 in memory. `schema.sql` / `data.sql`; Hibernate runs in `validate` mode. | EF Core, SQLite in memory, seeded at startup |
| "Today" | injected `java.time.Clock` | injected `TimeProvider` |
| Logging | SLF4J / Logback, request id in the log pattern | `ILogger`, `RequestId` scope |
| Tests | JUnit 5, Mockito, AssertJ, MockMvc | xUnit, NSubstitute, `WebApplicationFactory` |

Choices worth calling out:
- **The calculator is pure** (inputs in, result out, with "today" passed in). All the arithmetic and the term rule are unit tested in isolation without a database, web server or clock.
- **User scoping lives in the query** (`findByIdAndUserId`), so cross-user access cannot happen by forgetting a check. Another user's investment gets a 404, not a 403, so its existence is not revealed.
- **Price provider is an interface.** The stub stands in for a market-data service, and a missing price maps to 503 rather than a wrong number or a generic 500.
- **Single error shape**, produced in one place per stack.

## Tests

| | Java (43) | C# (47) |
|---|---|---|
| Calculator: gain, loss, break-even, weighted average, term boundaries, leap day, fractional shares, rounding, invalid input | 19 | 20 |
| Service (mocked repository and price provider): list, details, wrong owner, sold out, price failure, injected clock | 7 | 7 |
| Price provider | 2 | 2 |
| API end-to-end (real web layer, service, database; fixed clock): every status code and the exact response bodies | 15 | 18 |

## Assumptions and scope

- **Authentication and authorization are out of scope.** The `userId` in the URL stands in for the identity a gateway or auth layer would supply (for example a token claim). In production the user would come from the token, never from a URL the caller controls.
- **Current prices** come from a stub standing in for a market-data service.
- **Stocks, bonds and mutual funds** all use shares × price. Bond quoting conventions (for example price per 100 of par value) are not modeled.
- **Fully sold investments** (no purchase lots left) are not "current", so they are omitted from the list and return 404 on details.
- **Term of an investment with several purchases** uses the earliest purchase. Real tax accounting treats each lot separately; that is out of scope.
- **Data is in memory** and resets on restart. This keeps the project runnable with no setup. The repository interface is where a real database (the Nuix Discover stack uses SQL Server) would plug in.
- **.NET 10** is used rather than .NET 8, which left support in November 2026.
- **Not included:** caching, pagination, rate limiting, buy/sell/deposit/withdraw, Docker, CI/CD, and API documentation tooling, since none were part of the requirement.
