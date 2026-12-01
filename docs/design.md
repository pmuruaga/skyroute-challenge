# SkyRoute: diseño de arquitectura

Dec 1, 2026 · @Pablo

Diseño aprobado, con las simplificaciones de la revisión (sin código) para el módulo Flight Search & Booking, armada sobre el PDF del challenge y respetando tus cinco decisiones: capas Api / Application / Domain / Infrastructure, un `IFlightProvider` por aerolínea con su pricing, `decimal` para dinero, providers en paralelo y bookings en memoria detrás de un repositorio.

## Vista general

&#91;embedded content: capas y flujo · búsqueda y reserva\]

La búsqueda consulta todos los `IFlightProvider` a la vez y junta los resultados. Las ofertas quedan 15 minutos en un caché en memoria. La reserva toma la oferta de ese caché por su id, así el precio nunca sale del cliente.

## Estructura de la solución

Un repo con dos carpetas raíz: `backend/` (solución .NET con 4 proyectos + 1 de tests unitarios) y `frontend/` (Angular standalone). Las dependencias van hacia adentro: Api → Application → Domain, e Infrastructure → Application/Domain. Domain no referencia nada.

```text
skyroute/
├─ README.md
├─ backend/
│  ├─ SkyRoute.sln
│  ├─ src/
│  │  ├─ SkyRoute.Api/
│  │  │  ├─ Controllers/            FlightsController, BookingsController, AirportsController
│  │  │  ├─ Middleware/             ExceptionHandling → ProblemDetails (400, 404, 503)
│  │  │  └─ Program.cs              DI, AddMemoryCache, CORS para localhost:4200, Swagger
│  │  ├─ SkyRoute.Application/
│  │  │  ├─ Abstractions/           IFlightProvider, IOfferCache, IBookingRepository, IAirportCatalog
│  │  │  ├─ Flights/                FlightSearchService, SearchFlightsRequest, FlightOfferDto
│  │  │  ├─ Bookings/               BookingService, CreateBookingRequest, BookingDto
│  │  │  └─ Validation/             validadores FluentValidation
│  │  ├─ SkyRoute.Domain/
│  │  │  ├─ Flights/                FlightOffer, CabinClass
│  │  │  ├─ Bookings/               Booking, Passenger, BookingReference
│  │  │  ├─ Airports/               Airport
│  │  │  └─ Common/                 PriceRounding, DocumentType
│  │  └─ SkyRoute.Infrastructure/
│  │     ├─ Providers/
│  │     │  ├─ GlobalAir/           GlobalAirProvider, GlobalAirPricing, GlobalAirMockData
│  │     │  └─ BudgetWings/         BudgetWingsProvider, BudgetWingsPricing, BudgetWingsMockData
│  │     ├─ Caching/                MemoryOfferCache (IMemoryCache, 15 min)
│  │     ├─ Persistence/            InMemoryBookingRepository
│  │     ├─ Airports/               InMemoryAirportCatalog (6 aeropuertos hardcodeados)
│  │     └─ DependencyInjection.cs  AddInfrastructure(): registra providers, caché y repos
│  └─ tests/
│     └─ SkyRoute.UnitTests/        precios, búsqueda (agregación), validación del documento
└─ frontend/
   └─ src/app/
      ├─ core/                      api client, modelos TS, interceptor de errores
      ├─ features/search/           search-form, results-list, sort-bar
      ├─ features/booking/          booking-page, passenger-form, price-breakdown, confirmation
      └─ shared/                    pipes (money, duration), loading, empty-state
```

Sin MediatR, sin CQRS, sin AutoMapper: servicios de Application llamados directo por los controllers y mapeos explícitos.

## Dominio: entidades y value objects

El dominio es chico a propósito: siete tipos y un helper, sin lógica de infraestructura. Las reglas de precio no viven acá, viven en cada provider.

| Tipo | Clase | Campos clave | Regla que protege |
| --- | --- | --- | --- |
| `Airport` | record | Code (IATA), Name, City, CountryCode | Fuente de verdad para saber si la ruta es doméstica o internacional |
| `FlightOffer` | record inmutable | OfferId (GUID), Provider, FlightNumber, Origin, Destination, DepartureUtc/ArrivalUtc (`DateTimeOffset`), Cabin, Passengers, PricePerPassenger, TotalPrice (`decimal`), Currency | `Duration` = Arrival − Departure (calculado). Total = por pasajero × pasajeros |
| `Booking` | entidad | Reference, Offer (snapshot), Passenger, CreatedAtUtc, Status | Se crea solo desde una oferta que sigue en el caché |
| `Passenger` | value object | FullName, Email, DocumentType, DocumentNumber | Un solo pasajero, el titular. El tipo de documento coincide con la ruta |
| `BookingReference` | value object | Value (ej. `SKY-7F3K9Q`) | 6 chars alfanuméricos sin ambiguos (sin 0/O, 1/I) |
| `CabinClass` | enum | Economy, Business, First | Serializado como string en JSON |
| `DocumentType` | enum | NationalId, Passport | Derivado de la ruta, nunca enviado por el cliente |
| `PriceRounding` | helper estático | `Round(decimal)` | 2 decimales, el .5 redondea hacia arriba (`MidpointRounding.AwayFromZero`) |

## Reglas de precio

Cada provider calcula el precio por pasajero con su regla, redondea a 2 decimales, y recién después multiplica por la cantidad de pasajeros. Así "total" y "por persona" siempre cierran exacto en la UI.

**Contrato** (en Application/Abstractions): cada provider solo implementa la búsqueda.

- `IFlightProvider.Name`: "GlobalAir", "BudgetWings".
- `IFlightProvider.SearchAsync(FlightSearchCriteria, CancellationToken)` → lista de `FlightOffer` ya con precio final.

**Adentro de cada provider** hay dos piezas internas, sin interfaz compartida:

1. `XxxMockData`: genera la tarifa cruda (vuelo, horarios, `BaseFarePerPassenger` según cabina).
2. `XxxPricing`: una clase pura `decimal → decimal`, sin dependencias. Es lo que se testea unitariamente.

| Provider | Regla por pasajero | Ejemplo base → final | Total para 3 pax |
| --- | --- | --- | --- |
| GlobalAir | `round(base × 1.15, 2)` | 200.00 → 230.00 · 99.99 → 114.99 | 344.97 (114.99 × 3) |
| BudgetWings | `max(round(base × 0.90, 2), 29.99)` | 150.00 → 135.00 · 30.00 → 29.99 (piso) | 89.97 (29.99 × 3) |

**Detalles:**

- Dinero siempre en `decimal`, sin clase `Money`. El redondeo está en un solo lugar, `PriceRounding.Round()`, con `MidpointRounding.AwayFromZero`: el .5 sube, como se espera en un precio (10.30 × 1.15 = 11.845 → 11.85; el default de .NET daría 11.84).
- BudgetWings: el descuento se aplica solo sobre la tarifa base y el piso de 29.99 es por pasajero.
- Cabina: la diferencia Economy/Business/First está en la tarifa base que devuelve el mock (por ejemplo ×1, ×2.5, ×4), no en la regla de pricing.
- Moneda: todo en USD; `Currency` viaja en el DTO para no hardcodearlo en el front.

**Agregar un tercer proveedor** = una carpeta nueva en Infrastructure/Providers + una línea `services.AddScoped<IFlightProvider, NuevoProvider>()`. El servicio de búsqueda recibe `IEnumerable<IFlightProvider>` y no cambia. El front tampoco, porque `provider` es un string.

## Búsqueda en paralelo y agregación

`FlightSearchService` lanza todos los providers con `Task.WhenAll`, devuelve lo que haya llegado aunque un provider falle, y guarda las ofertas en el caché para la reserva.

1. Valida el request y resuelve origen/destino contra `IAirportCatalog`.
2. Por cada `IFlightProvider` arma una tarea envuelta en try/catch, con un timeout fijo de 3 s por provider (`CancellationTokenSource.CancelAfter`).
3. `Task.WhenAll` espera todas. Las que fallaron o vencieron se loguean y se reportan en `warnings` del response.
4. Junta las ofertas en una sola lista, ordenada por precio total como orden inicial. El orden final lo decide el front.
5. Guarda cada oferta en `IOfferCache` (sobre `IMemoryCache`) con su `offerId` como clave y 15 minutos de vida absoluta.
6. Si todos los providers fallan, responde 503. Si ninguno trae vuelos, responde 200 con lista vacía (el front muestra el empty state).

Los mocks tienen un `Task.Delay` corto y aleatorio (200 a 800 ms) para que el loading indicator se vea y el paralelismo sea demostrable en la entrevista.

## Contratos de endpoints

Cuatro endpoints REST, JSON en camelCase, enums como string, fechas ISO 8601 con offset, montos como número con 2 decimales. Errores en formato ProblemDetails, solo con tres códigos: 400, 404 y 503.

| Método | Ruta | Para qué | Éxito | Errores |
| --- | --- | --- | --- | --- |
| GET | `/api/airports` | Llenar los dropdowns del front | 200 | — |
| GET | `/api/flights/search` | Buscar en todos los providers | 200 (lista, puede ser vacía) | 400, 503 |
| POST | `/api/bookings` | Confirmar la reserva | 201 + `Location` | 400, 404 |
| GET | `/api/bookings/{reference}` | Ver una reserva (confirmación, refresh) | 200 | 404 |

### GET /api/airports

El front no hardcodea aeropuertos: los pide al back, que es quien decide doméstico vs. internacional. Son 6: EZE, AEP, COR y MDZ (Argentina), GRU (Brasil) y MAD (España). Los vuelos domésticos son solo entre aeropuertos argentinos.

```json
[
  { "code": "EZE", "name": "Ministro Pistarini", "city": "Buenos Aires", "countryCode": "AR", "countryName": "Argentina" },
  { "code": "MDZ", "name": "El Plumerillo", "city": "Mendoza", "countryCode": "AR", "countryName": "Argentina" },
  { "code": "GRU", "name": "Guarulhos", "city": "São Paulo", "countryCode": "BR", "countryName": "Brasil" },
  { "code": "MAD", "name": "Adolfo Suárez Madrid-Barajas", "city": "Madrid", "countryCode": "ES", "countryName": "España" }
]
```

### GET /api/flights/search

GET con query string porque es una lectura sin efectos. Solo ida. Ejemplo: `/api/flights/search?origin=EZE&destination=MAD&departureDate=2027-01-15&passengers=2&cabin=Economy`

```json
{
  "criteria": { "origin": "EZE", "destination": "MAD", "departureDate": "2027-01-15", "passengers": 2, "cabin": "Economy" },
  "isInternational": true,
  "requiredDocument": "Passport",
  "results": [
    {
      "offerId": "3f6c2a1e-8b4d-4c7a-9e21-5d0b7a9c4f10",
      "provider": "GlobalAir",
      "flightNumber": "GA1402",
      "origin": { "code": "EZE", "city": "Buenos Aires" },
      "destination": { "code": "MAD", "city": "Madrid" },
      "departureTime": "2027-01-15T22:30:00-03:00",
      "arrivalTime": "2027-01-16T15:45:00+01:00",
      "durationMinutes": 795,
      "cabin": "Economy",
      "price": { "perPassenger": 690.00, "passengers": 2, "total": 1380.00, "currency": "USD" }
    }
  ],
  "offersExpireAt": "2026-12-01T19:20:00Z",
  "warnings": [
    { "provider": "BudgetWings", "message": "Provider did not respond in time." }
  ]
}
```

`durationMinutes` lo calcula el back con fechas UTC. `isInternational` y `requiredDocument` van en la respuesta para que el front no tenga que deducirlos. `offersExpireAt` le avisa al front hasta cuándo puede reservar sin buscar de nuevo.

### POST /api/bookings

El cliente manda el `offerId` y los datos del titular, nunca el precio. El back busca la oferta en el caché: si expiró o no existe, responde 404. La cantidad de pasajeros y el precio salen de la oferta guardada, y el tipo de documento sale de la ruta.

```json
{
  "offerId": "3f6c2a1e-8b4d-4c7a-9e21-5d0b7a9c4f10",
  "passenger": {
    "fullName": "Pablo Muruaga",
    "email": "pablo@example.com",
    "documentNumber": "AAB123456"
  }
}
```

Respuesta 201, con header `Location: /api/bookings/SKY-7F3K9Q`. El mismo cuerpo devuelve el GET por referencia.

```json
{
  "reference": "SKY-7F3K9Q",
  "status": "Confirmed",
  "createdAt": "2026-12-01T19:08:12Z",
  "flight": {
    "provider": "GlobalAir",
    "flightNumber": "GA1402",
    "origin": { "code": "EZE", "city": "Buenos Aires" },
    "destination": { "code": "MAD", "city": "Madrid" },
    "departureTime": "2027-01-15T22:30:00-03:00",
    "arrivalTime": "2027-01-16T15:45:00+01:00",
    "cabin": "Economy"
  },
  "passenger": {
    "fullName": "Pablo Muruaga",
    "email": "pablo@example.com",
    "documentType": "Passport",
    "documentNumber": "*****3456"
  },
  "price": { "perPassenger": 690.00, "passengers": 2, "total": 1380.00, "currency": "USD" }
}
```

### Errores

```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.5.1",
  "title": "One or more validation errors occurred.",
  "status": 400,
  "errors": {
    "passenger.documentNumber": [ "Passport number must be 6 to 9 letters or digits." ]
  }
}
```

- 400: request inválido (campos, rangos, documento).
- 404: oferta expirada o inexistente en el caché, o referencia de reserva que no existe.
- 503: búsqueda donde fallaron todos los providers.

## Validaciones

Se valida en los dos lados con las mismas reglas: el front para la experiencia (Reactive Forms), el back porque es el único que manda (FluentValidation). La regla del documento la decide el back a partir de los países de los aeropuertos.

| Campo | Regla |
| --- | --- |
| origin / destination | Existen en el catálogo y son distintos |
| departureDate | Hoy o posterior |
| passengers | Entero de 1 a 9 |
| cabin | Economy, Business o First |
| fullName | Obligatorio, 2 a 100 caracteres, al menos nombre y apellido |
| email | Formato de email válido |
| documentNumber, ruta internacional | Label "Passport Number", 6 a 9 alfanuméricos `^[A-Z0-9]{6,9}$` |
| documentNumber, ruta doméstica (AR–AR) | Label "National ID", DNI argentino de 7 a 8 dígitos `^\d{7,8}$` |

Como los vuelos domésticos son solo argentinos, "National ID" es siempre un DNI. En el back las regex viven en un solo lugar, un `DocumentRules` por `DocumentType`, que usa el validador de FluentValidation.

## Frontend Angular

Dos rutas, componentes standalone y estado con signals en un servicio. Sin NgRx: para dos pantallas es sobreingeniería.

- **Rutas:** `/search` (formulario + resultados) y `/booking/:offerId` (resumen, desglose de precio, formulario del titular). Tras confirmar, `/booking/confirmation/:reference`.
- **Estado:** `FlightSearchStore` con signals: `criteria`, `results`, `loading`, `warnings`, `sortBy` y un `computed` `sortedResults`. El ordenamiento es un `computed` sobre la lista ya cargada, así que cambiar el orden no llama a la API (requisito 3.2).
- **Ordenamientos:** precio total ascendente y descendente, duración (`durationMinutes`) y hora de salida.
- **Precio en la lista:** "USD 1,380.00 total" como dato principal y "USD 690.00 por persona" debajo, en gris. Mismo formato en el desglose del booking: por pasajero × cantidad = total.
- **Formulario del titular:** Reactive Forms, un solo pasajero. El label y el validator del documento salen de `requiredDocument` de la búsqueda.
- **Estados de UI:** spinner mientras `loading`, empty state si `results` viene vacío, aviso no bloqueante si hay `warnings`, y los errores 400 del back mapeados a los campos.
- **Oferta expirada:** si el POST devuelve 404, se muestra "La oferta expiró, volvé a buscar" con un botón que repite la búsqueda con los mismos criterios. Lo mismo si se refresca `/booking` y se perdió el estado.

## Decisiones de la revisión

Todas las preguntas abiertas quedaron cerradas el 1 de diciembre de 2026. El criterio fue algo simple y bien terminado en 3 a 4 horas.

| Tema | Decisión |
| --- | --- |
| Reservar una oferta | Las ofertas de la búsqueda se guardan en `IMemoryCache` 15 min; el booking las busca por id y devuelve 404 si expiraron. Los providers solo implementan la búsqueda |
| Dinero | `decimal` + `PriceRounding.Round()`, el .5 sube. Sin clase `Money` |
| Tests | Un solo proyecto de tests unitarios: precios, búsqueda y validación del documento. Sin tests de API |
| Errores | Solo 400, 404 y 503. Timeout fijo de 3 s por provider |
| Aeropuertos | EZE, AEP, COR, MDZ (AR), GRU (BR), MAD (ES). Doméstico = solo Argentina |
| Pasajeros | Datos de un solo pasajero, el titular |
| Piso de BudgetWings | 29.99 por pasajero |
| Tipo de viaje | Solo ida |
| Validación | FluentValidation |
| Fallo de un provider | Resultados parciales + `warnings`; 503 solo si fallan todos |

## Trade-offs

Texto listo para el README.

- **Caché de ofertas en memoria en vez de re-cotizar con el provider.** Cada provider queda en un solo método y el precio reservado es exactamente el mostrado. A cambio, una oferta vence a los 15 minutos y el caché se pierde al reiniciar la API. Con APIs reales habría que re-confirmar precio y disponibilidad con la aerolínea antes de emitir.
- **Persistencia en memoria.** Las reservas se pierden al reiniciar y no escalan a más de una instancia. El repositorio está detrás de una interfaz, así que pasar a EF Core o a una base real no toca Application.
- **Un solo pasajero por reserva.** Se cargan los datos del titular aunque el precio sea para 1 a 9 pasajeros. Pedir los datos de cada uno cambia el formulario y el modelo pasa de un `Passenger` a una lista.
- **Agregar un provider toca una línea.** Hay que registrarlo en DI; el escaneo de assemblies no se justifica con dos providers.
- **Timeout fijo de 3 s.** Simple y suficiente con mocks; en producción iría en configuración y por provider, con reintentos.
- **Solo USD, solo ida, sin disponibilidad de asientos.** Fuera del alcance del challenge.
- **Validación de documento simplificada.** Pasaporte genérico de 6 a 9 alfanuméricos y DNI argentino de 7 a 8 dígitos; no valida formatos por país emisor.
- **Sin tests de API ni e2e.** La lógica con riesgo (precios, agregación, documento) está cubierta con tests unitarios; los de integración quedan como siguiente paso.
