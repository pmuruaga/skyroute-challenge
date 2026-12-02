Etapa 3A del frontend de SkyRoute (Angular 21, en `frontend/`): búsqueda, resultados y ordenamiento. La reserva va en la etapa siguiente, no la hagas ahora.

Stack: standalone components, signals, Reactive Forms, `HttpClient` y la nueva sintaxis de templates (`@if` / `@for` con `track`). Sin NgRx, sin librerías de UI: SCSS simple y prolijo. La UI va en inglés, como el challenge.

## 1. Base

- Reemplazá el placeholder de `app.html` por un header simple ("SkyRoute") y un `<router-outlet>`.
- En `app.config.ts` agregá `provideHttpClient(withFetch())`.
- La URL de la API va en una constante: `core/api/api.config.ts` → `API_BASE_URL = 'http://localhost:5170'`. CORS ya permite `http://localhost:4200`.
- Rutas:
  - `''` redirige a `search`.
  - `search` carga `SearchPage` con `loadComponent`.
  - `**` redirige a `search`.

## 2. Contratos (`core/api/models.ts`)

Interfaces que copian exactamente el JSON del backend:

```ts
type CabinClass = 'Economy' | 'Business' | 'First';
type DocumentType = 'NationalId' | 'Passport';
interface Airport { code: string; name: string; city: string; countryCode: string; countryName: string; }
interface Price { perPassenger: number; passengers: number; total: number; currency: string; }
interface FlightOffer {
  offerId: string; provider: string; flightNumber: string;
  origin: { code: string; city: string }; destination: { code: string; city: string };
  departureTime: string; arrivalTime: string; // ISO con el offset local del aeropuerto
  durationMinutes: number; cabin: CabinClass; price: Price;
}
interface SearchCriteria { origin: string; destination: string; departureDate: string; passengers: number; cabin: CabinClass; }
interface FlightSearchResponse {
  criteria: SearchCriteria; isInternational: boolean; requiredDocument: DocumentType;
  results: FlightOffer[]; offersExpireAt: string; warnings: { provider: string; message: string }[];
}
```

`core/api/skyroute-api.ts` expone `getAirports()` → `GET /api/airports` y `searchFlights(criteria)` → `GET /api/flights/search` con query params.

## 3. Estado (`features/search/flight-search.store.ts`, `providedIn: 'root'`)

- Signals: `response`, `loading`, `error` (string | null) y `sortBy`.
- `sortBy` puede valer `'price-asc' | 'price-desc' | 'duration' | 'departure'`.
- `sortedResults = computed(...)` ordena una copia de `response()?.results`:
  - Precio por `price.total`.
  - Duración por `durationMinutes`.
  - Salida por `Date.parse(departureTime)`.
- Cambiar el orden NUNCA llama a la API (requisito del PDF).
- `search(criteria)` pone `loading` en true, limpia `error` y llama a la API. En el error:
  - 400 → mensaje del primer error de `errors`.
  - 503 → "No airline is available right now. Please try again."
  - Cualquier otro → "Something went wrong. Please try again."
- `findOffer(offerId)` devuelve la oferta de la última respuesta. Lo va a usar la reserva.

## 4. Pantalla de búsqueda (`features/search/`)

**`SearchPage`** contiene el formulario y los resultados. Los criterios viven en la URL (`/search?origin=EZE&destination=MAD&departureDate=2027-01-15&passengers=2&cabin=Economy`):

- Al enviar el form, se navega con esos query params.
- La página escucha los query params y, si están completos, llama a `store.search(...)`. Así el refresh y el botón "atrás" funcionan.
- Si los criterios de la URL son iguales a los de la última respuesta, no se vuelve a buscar.

**`SearchForm`** (Reactive Forms):

| Campo | Control y validación |
| --- | --- |
| Origin, Destination | `<select>` con los aeropuertos de la API, formato "Buenos Aires (EZE), Argentina". Validador de grupo: distintos entre sí |
| Departure date | `<input type="date">` con `min` = hoy, requerido |
| Passengers | `<select>` de 1 a 9 |
| Cabin | `<select>` con Economy, Business y First Class |

- El form se precarga desde los query params.
- Los errores se muestran debajo de cada campo después de tocarlo.
- El botón Search queda deshabilitado mientras `loading`.

**`ResultsList`**:

- Spinner o skeleton mientras `loading`.
- Empty state claro si `results` viene vacío: "No flights found for this search. Try another date or route." (se prueba con COR → GRU).
- Aviso no bloqueante por cada warning: "BudgetWings is not available right now; showing other airlines."
- Selector "Sort by" con 4 opciones: Price low to high, Price high to low, Shortest duration, Earliest departure.
- Una fila o card por vuelo con:
  - Provider y flight number.
  - Hora de salida y de llegada en la hora LOCAL de cada aeropuerto, con "+1" si la llegada cae otro día.
  - Duración "13h 15m".
  - Cabina.
  - Precio total como dato principal ("USD 1,380.00 total") y, debajo y más chico, "USD 690.00 per person".
  - Botón Select que navega a `/booking/:offerId`. Esa ruta todavía no existe; la armamos en 3B.

**Pipes en `shared/`**:

- `localTime`: muestra `HH:mm` usando el offset que trae el string ISO, no la zona del navegador. Pasale a `DatePipe` el timezone sacado del string, por ejemplo `-03:00` → `'-0300'`.
- `duration`: convierte minutos en `"13h 15m"`.
- Para los montos usá `CurrencyPipe` con `'USD'` y `'code'`.

## 5. Tests (Vitest, ya configurado)

- [ ] `flight-search.store.spec.ts`: con 3 ofertas cargadas a mano en `response`, cada `sortBy` da el orden correcto, y cambiar `sortBy` no hace ninguna llamada HTTP (usá `HttpTestingController.verify()`).
- [ ] `local-time.pipe.spec.ts`: `'2027-01-15T22:30:00-03:00'` → `'22:30'`, y `'2027-01-16T15:45:00+01:00'` → `'15:45'`, sin importar la zona del navegador.
- [ ] `duration.pipe.spec.ts`: 795 → `'13h 15m'` y 40 → `'40m'`.

Al terminar corré `npm test` y `ng build`, y pasame la salida y la lista de archivos.
