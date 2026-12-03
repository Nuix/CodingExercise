# Investment Performance API: Java / Spring Boot

Requires **JDK 21**. Maven is not required (the wrapper is included).

```bash
./mvnw test              # run all 43 tests
./mvnw spring-boot:run   # start on http://localhost:8080
```

```bash
curl http://localhost:8080/api/v1/users/1/investments
curl http://localhost:8080/api/v1/users/1/investments/1
```

Layout: `domain/` (entities and the pure calculator), `repository/`, `pricing/`, `service/`, `api/` (controller, exception handler, request logging), `dto/`. Schema and seed data are in `src/main/resources/schema.sql` and `data.sql`.

The API, business rules, seed data, design and assumptions are described in [`../SOLUTION_README.md`](../SOLUTION_README.md).
