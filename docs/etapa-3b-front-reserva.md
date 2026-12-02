Etapa 3B del frontend de SkyRoute: pantalla de reserva y confirmación. Seguí el mismo estilo que la 3A: standalone, signals, Reactive Forms, `@if` / `@for`, sin librerías nuevas y UI en inglés. Reusá `FlightSearchStore`, los modelos y los pipes que ya existen.

## 1. API y modelos

Agregá a `models.ts`:

```ts
interface CreateBookingRequest { offerId: string; passenger: { fullName: string; email: string; documentNumber: string }; }
interface Booking {
  reference: string; status: 'Confirmed'; createdAt: string;
  flight: { provider: string; flightNumber: string; origin: { code: string; city: string }; destination: { code: string; city: string };
            departureTime: string; arrivalTime: string; cabin: CabinClass };
  passenger: { fullName: string; email: string; documentType: DocumentType; documentNumber: string }; // documentNumber viene enmascarado
  price: Price;
}
```

Y a `skyroute-api.ts`:

- `createBooking(req)` → `POST /api/bookings`. Responde 201 con `Booking`, o 400 o 404.
- `getBooking(reference)` → `GET /api/bookings/{reference}`. Responde 200 o 404.

## 2. Rutas (con `loadComponent`)

- `booking/:offerId` → `BookingPage`
- `booking/confirmation/:reference` → `ConfirmationPage`

Declará la de confirmación antes que la de `:offerId`.

## 3. `BookingPage` (`features/booking/`)

**Carga de la oferta**

- Toma la oferta con `store.findOffer(offerId)`, y `requiredDocument` e `offersExpireAt` de `store.response()`.
- Si no está (refresh o link directo), redirige a `/search` con los criterios de la última búsqueda como query params, o a `/search` a secas si no hay.

**Contenido**

1. **Resumen del vuelo:** ruta ("Buenos Aires (EZE) → Madrid (MAD)"), provider y número de vuelo, salida y llegada con los pipes `localTime` y `duration`, y cabina.
2. **Desglose de precio:** "USD 690.00 per person × 2 passengers = USD 1,380.00 total", con el total destacado.
3. **Formulario del titular** (un solo pasajero):

| Campo | Validación |
| --- | --- |
| Full name | Requerido, 2 a 100 caracteres, al menos dos palabras |
| Email | `Validators.email` + requerido |
| Documento, ruta internacional (`requiredDocument === 'Passport'`) | Label "Passport Number", hint "6 to 9 letters or digits", patrón `^[A-Za-z0-9]{6,9}$` |
| Documento, ruta doméstica (`'NationalId'`) | Label "National ID", hint "7 or 8 digits, no dots", patrón `^\d{7,8}$` |

Para el documento, armá una función pura `documentRule(type)` que devuelva `{ label, hint, validators }`. El label y el validador salen de ahí, en un solo lugar.

- Nota chica debajo del precio: "Price held until 16:20", con la hora local del navegador sacada de `offersExpireAt`.

**Confirm Booking**

- Marca todo como tocado; si el form es inválido, no envía.
- Deshabilita el botón mientras se envía.
- Manda el documento en mayúsculas y sin espacios.
- Si sale bien, navega a `/booking/confirmation/:reference`.

**Errores del backend**

- 400: cada clave de `errors` (`passenger.fullName`, `passenger.email`, `passenger.documentNumber`) va como `setErrors({ server: mensaje })` en el control que corresponde. Lo que no mapee, como mensaje general arriba del botón.
- 404: aviso "This offer has expired. Please search again." con un botón que vuelve a `/search` con los mismos criterios.
- Otro: "Something went wrong. Please try again."

## 4. `ConfirmationPage`

- Llama a `getBooking(reference)`, así funciona aunque se refresque la página.
- Muestra:
  - La referencia grande ("SKY-7F3K9Q").
  - El estado.
  - El resumen del vuelo.
  - El titular con el tipo de documento ("Passport Number" o "National ID") y el número enmascarado tal como viene.
  - El total con el desglose.
- Botón "New search" que va a `/search`.
- Si responde 404: "Booking not found" con el mismo botón.

## 5. Tests (Vitest)

- [ ] `document-rule.spec.ts`:
  - Passport acepta `'AAB123456'` y `'ab1234'`, y rechaza `'12345'` y `'ABC-1234'`.
  - NationalId acepta `'12345678'` y `'1234567'`, y rechaza `'123456'` y `'AB123456'`.
  - Los labels son "Passport Number" y "National ID".
- [ ] `booking-page.spec.ts`:
  - Con una oferta doméstica en el store, el label es "National ID".
  - Con una internacional, es "Passport Number".
  - Un 404 de `POST /api/bookings` (con `HttpTestingController`) muestra el aviso de oferta expirada.

Al terminar corré `npm test` y `ng build`, y pasame la salida y la lista de archivos. Después probá a mano:

- EZE→COR con un DNI.
- EZE→MAD con un pasaporte.
- EZE→MAD con un DNI: el front tiene que bloquearlo antes de enviar.
