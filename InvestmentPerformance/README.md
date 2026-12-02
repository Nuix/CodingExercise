# Investment Performance Web API

A read-only C# and ASP.NET Core API for listing a user's open investments and reporting the unrealized performance of an individual holding. The local demo uses sample stock, bond, and mutual fund holdings.

## Run locally

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). From the repository root, run the tests and start the API.

```sh
dotnet test InvestmentPerformance.sln --configuration Release
dotnet run --project src/InvestmentPerformance.Api -- --urls http://localhost:5080
```

With the server running, try these requests from another terminal.

```sh
curl -i http://localhost:5080/api/users/1/investments
curl -i http://localhost:5080/api/users/1/investments/101
curl -i http://localhost:5080/api/users/3/investments
curl -i http://localhost:5080/api/users/2/investments/102
```

## HTTP contract

| Method and path | Successful response |
| --- | --- |
| `GET /api/users/{userId}/investments` | `200 OK` with an array of objects containing `investmentId` and `name`. An existing user with no holdings receives `[]`. |
| `GET /api/users/{userId}/investments/{investmentId}` | `200 OK` with details for the requested holding. |

Both IDs are positive 32-bit integers. Invalid IDs receive `400 Bad Request`. An unknown user or a holding unavailable to that user receives `404 Not Found`. Unexpected errors receive a generic `500 Internal Server Error`. The API returns Problem Details with a trace ID for these errors and uses `Cache-Control: no-store` on responses.

Example detail response for user 1 and investment 101

```json
{
  "investmentId": 101,
  "name": "Example Technology Stock",
  "numberOfShares": 12.5,
  "costBasisPerShare": 80,
  "currentValue": 1175,
  "currentPrice": 94,
  "term": "long-term",
  "totalGainLoss": 175
}
```

## Calculation and scope

- Each holding represents one open purchase lot per user and investment. The per-share cost is the lot's purchase price. Supporting several lots would require a decision about how to report holdings with both short- and long-term lots.
- All prices are USD. Amounts use C# `decimal`, and the API preserves fractional-share precision without imposing a display rounding rule. Current value is shares × current price. Total gain or loss is current value − (shares × purchase price).
- The term uses the server's UTC calendar date. A holding is short-term through its one-year anniversary, inclusive, and long-term starting the next day. A February 29 purchase has its first anniversary on February 28 the following year.
- The sample store uses static prices and purchase dates generated relative to startup. User 1 has three holdings, user 2 has a separate lot in investment 101, and user 3 has no holdings.
- The API reports unrealized price gain or loss on open positions. Fees, dividends, bond interest, currency conversions, and trading operations are outside this scope.

## Testing and integration

The xUnit suite covers return calculations, the anniversary and leap-day rules, user-scoped reads, invalid IDs, empty holdings, and error responses. HTTP integration tests exercise the ASP.NET Core routes through the test host. ASP.NET Core logs request lifecycle events and unexpected exceptions. Use the response trace ID to correlate failures with service diagnostics.

The demo accepts sample user IDs from the route and is intended for local use. Before deployment with real holdings, authenticate requests and authorize portfolio access against the caller's identity. The asynchronous `IInvestmentStore` boundary can use SQL Server with a user-scoped holdings query and a current-price source that supplies quote timestamps. Choose a staleness policy before returning live valuations.
