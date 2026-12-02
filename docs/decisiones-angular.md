# Decisiones de Angular, para defenderlas en la entrevista

El proyecto usa Angular 21. Cada decisión, en una o dos frases y con la respuesta corta si te la discuten.

| Decisión | Qué es | Por qué |
| --- | --- | --- |
| **Standalone components** | Cada componente declara sus propios `imports`. No hay `NgModule`. | Es el default desde Angular 17 y hay menos código ceremonial. |
| **Signals para el estado** | `signal()` guarda un valor, `computed()` deriva otro y se recalcula solo cuando cambia lo que usa. | Angular 21 es *zoneless* por defecto: la pantalla se actualiza porque cambió un signal, no por magia de Zone.js. Es simple y fácil de seguir. |
| **Ordenamiento con `computed`** | `sortedResults` depende de `response` y `sortBy`. | Cambiar el orden solo cambia `sortBy`, así que no hay ninguna llamada a la API, que es lo que pide el PDF. Además está testeado. |
| **Un servicio store en lugar de NgRx** | `FlightSearchStore` con `providedIn: 'root'`: una sola instancia compartida por las dos pantallas. | Para dos pantallas, NgRx (actions, reducers, effects) es sobreingeniería. Si la app crece, el store se migra sin tocar los componentes. |
| **Reactive Forms** | El form se define en TypeScript (`FormGroup`, `Validators`) y el template solo lo enlaza. | Las validaciones son testeables y el validador del documento se elige por código según la ruta. No usé Signal Forms porque en v21 todavía son experimentales. |
| **Regla del documento en una función pura** | `documentRule(type)` devuelve label, hint y validadores. | El requisito de pasaporte vs. DNI queda en un solo lugar, se testea sin levantar componentes y espeja `DocumentRules` del backend. |
| **El backend decide el tipo de documento** | El front lee `requiredDocument` de la respuesta de búsqueda. | El front no duplica la lógica de países y el backend vuelve a validar igual. El front valida por experiencia de usuario; la autoridad es el backend. |
| **Criterios en la URL** | `/search?origin=EZE&...` | El refresh y el botón "atrás" funcionan, el link se puede compartir, y si la oferta expiró se vuelve a buscar con un clic. |
| **Horarios en hora local del aeropuerto** | Un pipe `localTime` usa el offset del string ISO. | Un vuelo EZE→MAD sale 22:30 hora de Buenos Aires y llega 15:45 hora de Madrid, sin importar dónde esté el usuario. Por defecto, `DatePipe` convertiría a la zona del navegador. |
| **`HttpClient` tipado + interfaces que copian los DTOs** | `models.ts` es el contrato con el backend. | Si cambia el JSON, falla la compilación y no la pantalla. El servicio devuelve Observables y el store los convierte en signals. |
| **Rutas con `loadComponent`** | Cada pantalla se carga cuando se navega a ella. | Lazy loading con una línea por ruta, sin módulos. |
| **Nueva sintaxis de templates** | `@if`, `@for (...; track offer.offerId)`. | Reemplaza a `*ngIf`/`*ngFor`. El `track` evita redibujar filas al reordenar. |
| **Sin librería de UI** | SCSS propio. | Menos dependencias y menos tiempo de setup. Angular Material se puede sumar después sin cambiar la lógica. |
| **Vitest** | Runner de tests que trae Angular 21 por defecto, en lugar de Karma. | Es más rápido y no necesita un navegador real. |

Si te preguntan qué harías con más tiempo: interceptor HTTP para errores globales, tests e2e con Playwright, i18n, y pasar a Signal Forms cuando salgan de experimental.
