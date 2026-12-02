# SkyRoute: Flight Search & Booking

A small slice of the SkyRoute travel aggregator. Users search one-way flights across two mocked airline providers (GlobalAir and BudgetWings), sort the results, and book a flight for one passenger. Built with .NET 10 (Web API) and Angular 21.

## Running locally

**Prerequisites:** .NET 10 SDK, and Node.js 20.19+ or 22.12+ with npm.

**Backend** (http://localhost:5170, Swagger at http://localhost:5170/swagger):

```bash
cd backend
dotnet run --project src/SkyRoute.Api --launch-profile http
```

**Frontend** (http://localhost:4200):

```bash
cd frontend
npm install
npm start
```

The frontend calls the API at `http://localhost:5170`. CORS is open for `http://localhost:4200`.

**Tests:**

```bash
cd backend && dotnet test     # pricing, search, document validation, booking
cd frontend && npm test       # sorting, time/duration pipes, document rule, booking page
```

**Useful routes to try:**

| Route | What it shows |
| --- | --- |
| EZE → MAD | International: the form asks for "Passport Number" |
| EZE → COR | Domestic: the form asks for "National ID" |
| AEP → COR, Economy | Includes a BudgetWings promo fare that hits the USD 29.99 minimum |
| COR → GRU | No flights: the empty state |

## Architecture

```
backend/
  src/SkyRoute.Api             Controllers, ProblemDetails exception handler, DI, CORS, Swagger
  src/SkyRoute.Application     FlightSearchService, BookingService, DTOs, FluentValidation validators, abstractions
  src/SkyRoute.Domain          FlightOffer, Booking, Passenger, Airport, BookingReference, PriceRounding, DocumentRules
  src/SkyRoute.Infrastructure  Airline providers (mocks + pricing), offer cache, in-memory booking repository, airport catalog
  tests/SkyRoute.UnitTests
frontend/src/app
  core/api                     Typed API client and models that mirror the backend DTOs
  features/search              Search form, results list, FlightSearchStore (signals)
  features/booking             Booking page, confirmation page, document rule
  shared                       localTime and duration pipes
docs/                          Design document and the prompts used to build the project
```

**Key decisions**

- **Simple layered backend.** The layers are Api, Application, Domain and Infrastructure, with dependencies pointing inward. There is no MediatR, CQRS or AutoMapper: controllers call application services, and mappings are written by hand.
- **One `IFlightProvider` per airline.** Each provider owns its mock data and its pricing rule. They are registered in DI, and the search service receives `IEnumerable<IFlightProvider>`, so a new airline is a new class plus one registration line.
- **Pricing rules are pure functions.** Each rule (`GlobalAirPricing`, `BudgetWingsPricing`) is unit tested in isolation.
  - GlobalAir: base × 1.15.
  - BudgetWings: max(base × 0.90, 29.99), with the discount applied only to the base fare.
- **Money in `decimal`.** The price is computed and rounded per passenger (2 decimals, half rounds up), then multiplied by the number of passengers. This way "total" and "per person" always add up in the UI.
- **Parallel provider calls.** Providers are queried with `Task.WhenAll` and a fixed 3-second timeout each. If one fails or times out, the response still has the other results plus a `warnings` entry. The API returns 503 only when every provider fails.
- **The server owns the price.** Search results are cached for 15 minutes (`IMemoryCache`), and a booking only sends the `offerId`. The backend takes price and passenger count from the cached offer, and returns 404 if the offer expired.
- **The document rule comes from the route.** International routes (different countries) require a passport (6–9 letters or digits). Domestic routes require a National ID (Argentine DNI, 7–8 digits). The backend derives the document type from the airports and validates it with FluentValidation. The frontend reads `requiredDocument` from the search response to set the label and validator.
- **Small error surface.** Errors are 400 (validation), 404 (expired offer or unknown booking) and 503 (no provider available), all as ProblemDetails.
- **Angular frontend.**
  - Standalone components and signals, with a single `FlightSearchStore` service instead of NgRx.
  - Sorting is a `computed` over the loaded results, so changing the order never calls the API.
  - Search criteria live in the URL, so refresh and "search again" work.
  - Times are shown in each airport's local time.
  - Forms use Reactive Forms.

## Trade-offs

- **Offer cache instead of re-pricing with the provider.** Providers only implement search, and the booked price is exactly the price shown. On the other hand, offers expire after 15 minutes and are lost on restart. With real airline APIs, price and availability would be re-confirmed before issuing the ticket.
- **In-memory persistence.** Bookings are lost on restart and don't scale beyond one instance. The repository sits behind an interface, so moving to EF Core or a real database doesn't touch the Application layer.
- **One passenger's details per booking.** The price covers 1 to 9 passengers, but only the lead passenger's details are collected. Collecting everyone's would change the form and turn `Passenger` into a list.
- **No retry on booking reference collisions.** References are 6 characters from a 32-character alphabet (about 1 billion combinations). A collision is very unlikely, but it would currently return a 500 instead of retrying.
- **Adding a provider touches one line.** It has to be registered in DI. Assembly scanning isn't worth it for two providers.
- **Fixed 3-second timeout.** It is simple and enough for mocks. In production it would be configurable per provider, with retries.
- **Simplified document validation.** It uses a generic 6–9 character passport format and the Argentine DNI format, with no per-country passport rules.
- **No API or end-to-end tests.** The risky logic (pricing, aggregation, document rules) is covered by unit tests on both sides. Integration tests with `WebApplicationFactory` and e2e tests would be the next step.

## Known limitations

- USD only, one-way trips only, and no seat availability.
- Mock flights are random on each search: same route and date, different times.
- The airport list is fixed at 6 airports in 3 countries (Argentina, Brazil, Spain). Domestic routes exist only within Argentina.
- The frontend's API URL is a constant (`core/api/api.config.ts`), and there are no environment files.
- No authentication, payment or emails.

## How AI was used

- **Design and review:** Claude.
  - Read the challenge PDF.
  - Proposed the architecture, contracts and pricing model, which I reviewed and simplified.
  - Reviewed the generated code against the design and the PDF at each stage. For example, it caught that the BudgetWings minimum and the empty state could not be seen with the original mock data, and that "domestic" was hard-coded to Argentina.
- **Implementation:** Cursor, guided by one prompt per stage.
- **Prompts:** all the design documents and prompts are saved in `docs/`: `design.md`, `etapa-2-backend.md`, `etapa-3a-front-busqueda.md`, `etapa-3b-front-reserva.md` and `decisiones-angular.md`.

Each stage was built on its own branch, tested and checked manually before being merged through a pull request.
