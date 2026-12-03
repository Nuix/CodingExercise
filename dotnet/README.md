# Investment Performance API: C# / ASP.NET Core

Requires the **.NET 10 SDK**.

```bash
dotnet test                                          # run all 47 tests
dotnet run --project InvestmentPerformance.Api       # start on http://localhost:5080
```

```bash
curl http://localhost:5080/api/v1/users/1/investments
curl http://localhost:5080/api/v1/users/1/investments/1
```

Layout (`InvestmentPerformance.Api/`): `Domain/` (entities and the pure calculator), `Data/` (EF Core, repository, seed data), `Pricing/`, `Services/`, `Controllers/`, `Middleware/` (exception handling, request logging), `Dtos/`. Tests are in `InvestmentPerformance.Tests/`.

The API, business rules, seed data, design and assumptions are described in [`../SOLUTION_README.md`](../SOLUTION_README.md).
