# Order API interview exercise - ASP.NET Core 8

This is the ASP.NET Core 8 version of the Java exercise. It uses
constructor-based dependency injection:
controller -> service -> repository (in-memory array). The repository starts
with five sample orders (IDs 1-5). Changes are lost when the application stops.

Requires the .NET 8 SDK or a newer SDK capable of targeting .NET 8, and the
.NET 8 ASP.NET Core runtime. From the repository root on Windows:

```powershell
dotnet run --project .\dotnet8\OrderApi\OrderApi.csproj
```

The launch profile listens at `http://localhost:8080`. Use
`--no-launch-profile --urls http://localhost:5000` after the project argument
to choose a different address.

Endpoints:

- `POST /orders` accepts `{"product":"Keyboard","quantity":1}` and returns
  HTTP 201 with a `Location` header.
- `GET /orders` lists orders.
- `GET /orders/{id}` returns an order, or HTTP 404 if it does not exist.
- `OrderService` validates input: product is required (trimmed, max 255
  characters), quantity must be 1-1000, and order IDs must be positive.
  Invalid input returns HTTP 400. Trimming follows Java `String.trim()`:
  leading and trailing characters through U+0020 are removed.
- New orders start at ID 6; the array can grow to 100 slots. Once IDs 1-100
  have been assigned, another creation fails with HTTP 500, as in the
  original exercise.

## Interview scenario

This exercise intentionally contains the same repository bug as the Java
version. Creating another order overwrites the previous order. It is not
suitable for production.

```powershell
Invoke-RestMethod http://localhost:8080/orders
Invoke-RestMethod http://localhost:8080/orders -Method Post -ContentType 'application/json' -Body '{"product":"Desk Lamp","quantity":1}'
Invoke-RestMethod http://localhost:8080/orders -Method Post -ContentType 'application/json' -Body '{"product":"Notebook","quantity":2}'
Invoke-RestMethod http://localhost:8080/orders
```

Expected correct behavior: seven separate orders. Actual exercise behavior:
five remain (IDs 2-5 and 7), and `/orders/1` and `/orders/6` return 404.

Interviewer note: Ask the candidate to trace how order IDs map to array
positions and why earlier orders disappear.

Run the integration and repository tests from the repository root:

```powershell
dotnet test .\dotnet8\OrderExercise.sln
```

The API tests characterize the intentional bug; the candidate should update
the corresponding assertions when fixing it. The test project restores its
xUnit dependencies from NuGet on the first run.
