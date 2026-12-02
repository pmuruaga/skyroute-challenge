Vamos con la etapa 2 del backend de SkyRoute: búsqueda en paralelo con resultados parciales, caché de ofertas, booking con validación de documento y los endpoints. Seguí el diseño ya acordado y mantenelo simple: nada de MediatR, CQRS, AutoMapper ni proyectos nuevos. Los mapeos se escriben a mano. Usá los nombres y tipos que ya existen.

## Qué NO tocar

- Pricing (`GlobalAirPricing`, `BudgetWingsPricing`, `PriceRounding`), mocks de providers y `RoutePlan`.
- Entidades de dominio: `FlightOffer`, `Airport`, `Booking`, `Passenger`, `BookingReference`. Solo agregá algo si es estrictamente necesario, y avisame.
- Frontend: queda para la etapa siguiente.
- Los tests existentes tienen que seguir pasando.

## 1. FlightSearchService (modificá el existente en `SkyRoute.Application/Flights`)

Ya filtra las salidas anteriores a "ahora" con `TimeProvider`. Mantené ese filtro y agregá:

1. Una constante fija `ProviderTimeout = TimeSpan.FromSeconds(3)`, sin configuración.
2. Por cada provider, una tarea con su propio `CancellationTokenSource` vinculado al token del request. Creá el timeout con `new CancellationTokenSource(ProviderTimeout, _time)`, o sea con el `TimeProvider`, para poder testearlo sin esperar 3 s. Creá los CTS de forma sincrónica, antes del primer `await`.
3. `Task.WhenAll` sobre todas las tareas. Cada tarea captura sus propios errores:
   - Timeout del provider (`OperationCanceledException` sin que se haya cancelado el request): warning `"Provider did not respond in time."`.
   - Cualquier otra excepción: se loguea con `ILogger<FlightSearchService>` y genera el warning `"Provider is unavailable."`.
   - Si se canceló el request mismo, la excepción se propaga.
4. Si fallaron TODOS los providers, se lanza `AllProvidersFailedException` (→ 503). Un provider que devuelve lista vacía no cuenta como falla.
5. Las ofertas se ordenan por `TotalPrice` ascendente y se guardan en `IOfferCache` (punto 2).
6. Devuelve un `FlightSearchResult(IReadOnlyList<FlightOffer> Offers, IReadOnlyList<ProviderWarning> Warnings, DateTimeOffset OffersExpireAt)`, con `ProviderWarning(string Provider, string Message)`.
7. La validación del request (punto 4) se hace al principio del método. Los códigos de aeropuerto se resuelven contra `IAirportCatalog` para armar el `FlightSearchCriteria`.

Paquete a sumar en Application: `Microsoft.Extensions.Logging.Abstractions`.

## 2. Caché de ofertas

- `IOfferCache` en `Application/Abstractions` con dos métodos:
  - `DateTimeOffset Store(IEnumerable<FlightOffer> offers)`, que devuelve el vencimiento.
  - `FlightOffer? Find(Guid offerId)`.
- `MemoryOfferCache` en `Infrastructure/Caching` sobre `IMemoryCache`, con clave `offer:{offerId}` y `AbsoluteExpirationRelativeToNow` de 15 minutos fijos. El vencimiento devuelto es `TimeProvider.GetUtcNow() + 15 min`.
- Registrá `AddMemoryCache()` y `IOfferCache` como singleton en `AddInfrastructure`.
- Paquete a sumar en Infrastructure: `Microsoft.Extensions.Caching.Memory`.

## 3. Booking

**Repositorio**

- `IBookingRepository` en `Application/Abstractions`:
  - `bool TryAdd(Booking booking)`, que devuelve false si la referencia ya existe.
  - `Booking? Find(string reference)`.
- `InMemoryBookingRepository` en `Infrastructure/Persistence` con `ConcurrentDictionary`, registrado como singleton.

**BookingService** (`Application/Bookings`)

`CreateAsync(CreateBookingRequest request, CancellationToken ct)`:

1. Valida los campos básicos del request (punto 4) y devuelve 400 si fallan.
2. Busca la oferta con `IOfferCache.Find(request.OfferId)`. Si no está (expiró o no existe), lanza `NotFoundException` (→ 404) con el mensaje `"The offer has expired or does not exist. Please search again."`.
3. Calcula el documento requerido con `Airport.RequiredDocument(offer.Origin, offer.Destination)`. El cliente nunca manda el tipo de documento.
4. Valida el número de documento contra ese tipo (punto 4) y devuelve 400 si falla.
5. Normaliza los datos: trim de todo, y para pasaporte también mayúsculas.
6. Arma `new Passenger(fullName, email, documentType, documentNumber)` y `Booking.Confirm(offer, passenger, _time.GetUtcNow())`.
7. Llama a `TryAdd`. Si la referencia choca, reintenta hasta 3 veces con una referencia nueva.
8. Devuelve un `BookingDto`.

El precio y la cantidad de pasajeros salen siempre de la oferta cacheada.

`GetByReference(string reference)`: si no existe, lanza `NotFoundException`.

## 4. Validaciones con FluentValidation

Registrá los validadores a mano en DI (son pocos). En los servicios llamá a `ValidateAndThrowAsync`.

**`SearchFlightsRequestValidator`**

| Campo | Regla |
| --- | --- |
| `origin`, `destination` | Obligatorios, existen en `IAirportCatalog` y son distintos entre sí |
| `departureDate` | Mayor o igual a la fecha UTC de hoy menos 1 día. Es tolerancia por zona horaria: el filtro de salidas pasadas ya cubre el resto |
| `passengers` | Entre 1 y 9 |
| `cabin` | Valor válido del enum `CabinClass` |

**`CreateBookingRequestValidator`** (campos básicos)

| Campo | Regla |
| --- | --- |
| `offerId` | No vacío |
| `passenger.fullName` | Obligatorio, 2 a 100 caracteres, al menos dos palabras |
| `passenger.email` | `EmailAddress()` |
| `passenger.documentNumber` | Obligatorio |

**`DocumentNumberValidator`**

- Recibe un `record DocumentCheck(DocumentType Type, string Number)`.
- Las reglas viven en una clase estática `DocumentRules` en `Domain/Common`, con la regex y el mensaje por tipo:
  - `Passport`: `^[A-Z0-9]{6,9}$`, aplicada después de trim y mayúsculas. Mensaje: `"Passport number must be 6 to 9 letters or digits."`.
  - `NationalId` (DNI argentino): `^\d{7,8}$`. Mensaje: `"National ID must be 7 or 8 digits."`.
- El error tiene que salir con la clave `passenger.documentNumber` (usá `OverridePropertyName`).

## 5. Endpoints (`SkyRoute.Api/Controllers`, con `[ApiController]`)

JSON en camelCase, enums como string (`JsonStringEnumConverter` global), fechas ISO 8601 con offset.

| Método | Ruta | Respuesta |
| --- | --- | --- |
| GET | `/api/airports` | 200, `[{ code, name, city, countryCode, countryName }]` |
| GET | `/api/flights/search?origin=EZE&destination=MAD&departureDate=2027-01-15&passengers=2&cabin=Economy` | 200 (puede venir con lista vacía), 400, 503 |
| POST | `/api/bookings` | 201 con `Location: /api/bookings/{reference}`, 400, 404 |
| GET | `/api/bookings/{reference}` | 200, 404 |

Request y response del search como `[FromQuery] SearchFlightsRequest`:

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
  "warnings": [ { "provider": "BudgetWings", "message": "Provider did not respond in time." } ]
}
```

- `isInternational` y `requiredDocument` se calculan con `Airport.IsDomesticRoute` y `Airport.RequiredDocument`.
- `departureTime`/`arrivalTime` salen de `DepartureUtc`/`ArrivalUtc`, que ya traen el offset local de cada aeropuerto.
- `durationMinutes = (int)offer.Duration.TotalMinutes`.

Request del booking:

```json
{
  "offerId": "3f6c2a1e-8b4d-4c7a-9e21-5d0b7a9c4f10",
  "passenger": { "fullName": "Pablo Muruaga", "email": "pablo@example.com", "documentNumber": "AAB123456" }
}
```

Response del booking (el GET por referencia devuelve el mismo cuerpo):

```json
{
  "reference": "SKY-7F3K9Q",
  "status": "Confirmed",
  "createdAt": "2026-12-01T19:08:12Z",
  "flight": {
    "provider": "GlobalAir", "flightNumber": "GA1402",
    "origin": { "code": "EZE", "city": "Buenos Aires" },
    "destination": { "code": "MAD", "city": "Madrid" },
    "departureTime": "2027-01-15T22:30:00-03:00",
    "arrivalTime": "2027-01-16T15:45:00+01:00",
    "cabin": "Economy"
  },
  "passenger": { "fullName": "Pablo Muruaga", "email": "pablo@example.com", "documentType": "Passport", "documentNumber": "*****3456" },
  "price": { "perPassenger": 690.00, "passengers": 2, "total": 1380.00, "currency": "USD" }
}
```

En la respuesta, `documentNumber` va enmascarado: asteriscos y los últimos 4 caracteres.

## 6. Errores: solo 400, 404 y 503

Un `IExceptionHandler` (`Api/Middleware/ApiExceptionHandler`) registrado con `AddExceptionHandler` + `AddProblemDetails` + `UseExceptionHandler`:

- `FluentValidation.ValidationException` → 400 `ValidationProblemDetails`, con `errors` agrupados por propiedad en camelCase (por ejemplo `passenger.documentNumber`).
- `NotFoundException` → 404 `ProblemDetails` con el mensaje.
- `AllProvidersFailedException` → 503 `ProblemDetails` con `"No airline provider is available right now. Please try again."`.
- Cualquier otra excepción → 500 genérico, sin detalles. Es la red de seguridad: no debería pasar.

Las excepciones propias van en `Application/Common/Exceptions.cs`. Los 400 automáticos de `[ApiController]` por model binding (por ejemplo una fecha mal formada) quedan como están.

## 7. Registro en `Program.cs`

Agregá `FlightSearchService` (ya está), `BookingService` y los validadores como scoped, y el exception handler. No cambies CORS ni el resto.

## 8. Tests unitarios (en `SkyRoute.UnitTests`)

Paquete a sumar: `Microsoft.Extensions.TimeProvider.Testing` (para `FakeTimeProvider`). Usá providers y caché falsos escritos a mano, sin librerías de mocking.

**`Flights/FlightSearchServiceTests`** (extendé el existente y mantené sus 2 tests):

- [ ] Dos providers OK: junta las ofertas, ordenadas por total ascendente, sin warnings.
- [ ] Un provider lanza excepción: vienen las ofertas del otro y un warning con el nombre del que falló.
- [ ] Un provider no responde (espera `Task.Delay(Timeout.Infinite, ct)`): arrancá la búsqueda sin `await`, hacé `fakeTime.Advance(TimeSpan.FromSeconds(3))` y verificá el warning `"Provider did not respond in time."` y las ofertas del otro.
- [ ] Fallan todos: lanza `AllProvidersFailedException`.
- [ ] Todos devuelven lista vacía: resultado vacío, sin warnings, sin excepción.
- [ ] Las ofertas quedan en el caché, y `OffersExpireAt` es ahora + 15 min.
- [ ] Request inválido (mismo origen y destino, aeropuerto inexistente, 0 o 10 pasajeros): lanza `ValidationException`.

**`Bookings/DocumentNumberValidatorTests`** (`TestValidate` de FluentValidation):

- [ ] `NationalId`: válidos `"12345678"` y `"1234567"`; inválidos `"123456"`, `"123456789"`, `"AB123456"` y vacío.
- [ ] `Passport`: válidos `"AAB123456"`, `"ab1234"` (se normaliza) y `"123456789"`; inválidos `"12345"`, `"ABC-1234"` y `"AAB1234567"`.

**`Bookings/BookingServiceTests`**:

- [ ] Ruta doméstica (EZE–COR) con DNI válido: se crea la reserva con `DocumentType.NationalId`.
- [ ] Ruta doméstica con un pasaporte `"AAB123456"`: `ValidationException` sobre `passenger.documentNumber`.
- [ ] Ruta internacional (EZE–MAD) con DNI `"12345678"`: `ValidationException`. Con `"AAB123456"`: reserva con `DocumentType.Passport`.
- [ ] Oferta que no está en el caché: `NotFoundException`.
- [ ] El precio de la reserva es el de la oferta cacheada (por pasajero × pasajeros), y la referencia cumple `BookingReference.IsValid`.
- [ ] `GetByReference` con una referencia inexistente: `NotFoundException`.

## Al terminar

Corré `dotnet build` y `dotnet test` desde `backend/`, y pasame la salida. Probá con Swagger una búsqueda EZE→MAD y una reserva con el `offerId` que devuelva. Listame los archivos creados y modificados.
