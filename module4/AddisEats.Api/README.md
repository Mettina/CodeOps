# Addis Eats API

ASP.NET Core Web API (controllers) behind the Addis Eats frontend.
IBT CodeOps, .NET track. Capstone repository, started on Day 55.

## Authentication (Day 61)

The API uses 15-minute JWT access tokens and 14-day opaque refresh tokens. Seed login users all use password `Addis123!`:

| Phone | Role |
|---|---|
| `0911111111` | Customer |
| `0922222222` | Restaurant |
| `0933333333` | Courier |

`Jwt:SigningKey` is temporary development configuration until Day 63 introduces a secure secret store.

## Authorization (Day 62)

The fallback policy requires authentication unless an endpoint explicitly opts into anonymous access. Restaurant and menu browsing, health checks, and register/login/refresh/logout are public. The `/admin` branch uses its API-key middleware. Lab routes require a bearer token.

| Operation | Anonymous | Customer | Restaurant | Courier |
|---|---:|---:|---:|---:|
| Browse restaurants and menus | Yes | Yes | Yes | Yes |
| Place an order | No | Yes | No | No |
| Read an order | No | Own orders | Orders for owned restaurant | Assigned orders only |
| Cancel an order (`PATCH status=Cancelled`) | No | Own orders | Orders for owned restaurant | No |
| Update order status | No | No | Orders for owned restaurant | Assigned orders only |
| Create/edit/delete a menu item | No | No | Own restaurant only, verified | No |
| View payment detail | Not implemented | Not implemented | Not implemented | Not implemented |

Order resource authorization loads the order first, then checks the operation against its customer, restaurant, or courier user ID. Missing orders return 404 before authorization; an existing resource the caller cannot access returns 403. The seeded Customer account owns newly placed orders when it is logged in; the seeded Restaurant account (user id 2) owns restaurant 1. No courier assignment flow exists yet, so couriers cannot read or update any order.

## API regression suite (Day 69)

The committed Postman/Newman suite is in `tests/`:

```powershell
npm install --global newman newman-reporter-htmlextra
dotnet run --project .\AddisEats.Api.csproj --launch-profile http
```

In a second terminal:

```powershell
$env:TEST_PASSWORD = "YourTestPassword123!"
$env:SEED_PASSWORD = "Addis123!"
$env:RESTAURANT_PASSWORD = "Addis123!"
newman run .\tests\AddisEats.postman_collection.json `
  --environment .\tests\local.postman_environment.json `
  --env-var "customerPassword=$env:TEST_PASSWORD" `
  --env-var "secondCustomerPassword=$env:SEED_PASSWORD" `
  --env-var "restaurantPassword=$env:RESTAURANT_PASSWORD" `
  --env-var "restaurantPassword=$env:SEED_PASSWORD" `
  --reporters cli,htmlextra `
  --reporter-htmlextra-export .\docs\api-tests.html
```

The environment template contains no real password or token. Generated customer
phones avoid database accumulation, and teardown cancels the order created by the
run. Run the suite twice in a row against a stable database to confirm repeatability.

The `VerifiedRestaurant` policy combines the `Restaurant` role with a `verified=true` claim. A new account cannot self-verify; only the seeded restaurant account currently has the claim. Resource handlers additionally confirm that the restaurant user owns the restaurant being changed. A role is a category, while verification is an independent condition, so a roles-only attribute cannot express this AND rule.

401 means the caller is not authenticated. 403 means the caller is authenticated but lacks the required role or resource permission; clients should not refresh on 403. Swagger documents these responses on protected operations.

## Run it

```powershell
git clone <repo-url>
cd <repo>\AddisEats.Api
dotnet run --launch-profile https
```

Swagger UI: **https://localhost:7129/swagger**
If the browser warns about the certificate, run `dotnet dev-certs https --trust` once.

## Complaint classification (Day 67)

Customers can submit a complaint against their own order with
`POST /api/v1/orders/{orderId}/complaints`. The API stores it and returns `201 Created`
before the background worker attempts classification. Poll the returned `Location`
(`GET /api/v1/orders/{orderId}/complaints/{complaintId}`) for `Pending`, `Classified`,
or `Fallback`. The response never includes the submitted text. Only the owning customer
can create or read the complaint.

Categories are `Late`, `MissingItem`, `FoodQuality`, `Payment`, `Courier`, and `Other`.
If AI is disabled or classification fails, the complaint stays stored and is marked
`Other` / `Fallback`. AI is disabled by default. To enable Gemini locally, store the
key in .NET user-secrets (never in `appsettings.json` or source control):

```powershell
dotnet user-secrets init
dotnet user-secrets set "Ai:ApiKey" "<your-gemini-api-key>"
dotnet user-secrets set "Ai:Enabled" "true"
```

The configured OpenAI-compatible endpoint is Gemini's
`https://generativelanguage.googleapis.com/v1beta/openai/`; the model name is configurable
through `Ai:Model`. The worker redacts Ethiopian phone-number patterns and common
explicit/street-address patterns before sending text. Free-text address detection is
heuristic and cannot guarantee removal of every personal detail. Tests use fake AI
responses and do not call Gemini.

## Background jobs and concurrency (Day 68)

`OrderEventBus` is a bounded in-memory `Channel<IBackgroundJob>` with capacity 1000
and `FullMode.Wait`. Order and complaint requests await enqueueing before returning;
when the queue is full, this applies backpressure instead of dropping work. The single
hosted worker creates a DI scope for each job and dispatches notification events,
complaint classification, upload sweeps, and restaurant digests.

| Job | Trigger | Behavior |
|---|---|---|
| Customer/restaurant/courier notifications | Order events | Runs in the background after the request queues the event |
| Complaint classification | Complaint submitted | Classifies redacted text; failure remains a visible fallback |
| Orphaned upload sweep | Hourly scheduler | Deletes only unreferenced GUID-named uploads older than one hour |
| Restaurant daily digest | 21:00 Africa/Addis_Ababa | Emails each configured restaurant owner that day's order count and total |

Hosted schedulers stop before the worker. On graceful shutdown the worker closes the
queue and drains accepted jobs; the host allows up to 30 seconds. If that timeout is
reached, in-progress work is canceled. The queue is process-local and **not durable**:
accepted jobs can still be lost on a crash or forced termination. Use a persistent
broker/queue before treating these notifications as durable delivery.

`POST /api/v1/lab/concurrency/counter/reset`, `/increment`, and `GET /counter` are
authenticated lab endpoints. The singleton counter uses `Interlocked` for updates.
To repeat the 50-request exercise, reset it, send 50 concurrent POSTs to `/increment`,
then GET `/counter`; expect 50. The reset endpoint is only for this lab.

Focused coverage in `AddisEats.Api.Tests` checks bounded-queue backpressure, scheduler
time conversion, graceful queue draining, orphan safety, and 50 concurrent increments.

### Local order-response timing

Measured eight authenticated `POST /api/v1/orders` requests per build over loopback
with the same .NET 9 runtime, payload, `HttpClient`, and AI disabled; each instance
received a couple of warm-up orders first. The baseline was the existing Day 67/65
worker with an unbounded queue. Median response time was 5.1 ms before and 5.4 ms
after the bounded queue change. With only eight samples, p95 is the maximum: 7.4 ms
before and 21.1 ms after. This small run does not demonstrate a latency improvement.
Order notifications were already asynchronous before Day 68; the change adds bounded
capacity and backpressure, not a new claim that request handling no longer waits for
email/SMS.

## API design (Day 57)

Every route, status code and error shape follows this design. Base path `/api/v1`. All money is in ETB and stored as `decimal`.

### Route table

| Method | Path | Purpose | Success | Failures |
|---|---|---|---|---|
| GET | `/restaurants` | List and filter restaurants | 200 (empty `data` if nothing matches) | 400 `VALIDATION_FAILED` (bad or out-of-range `page`/`limit`, unparseable `maxFeeEtb`) |
| GET | `/restaurants/{id:int}` | Read one restaurant | 200 | 404 `RESTAURANT_NOT_FOUND` |
| GET | `/restaurants/{id:int}/menu` | Menu of one restaurant | 200 (empty `data` if the category has no items) | 404 `RESTAURANT_NOT_FOUND` |
| GET | `/menu` | List menu items | 200 | 400 `VALIDATION_FAILED` |
| GET | `/menu/{id:int}` | Read one menu item | 200 | 404 `MENU_ITEM_NOT_FOUND` |
| DELETE | `/menu/{id:int}` | Remove a menu item owned by the authenticated restaurant (deleting twice is not an error) | 204, no body | 401, 403, 404 |
| POST | `/menu` | Create a menu item for an owned restaurant | 201 + `Location` | 400 (invalid fields), 401, 403, 404 |
| PUT | `/menu/{id:int}` | Edit a menu item owned by the authenticated restaurant | 200 | 400, 401, 403, 404 |
| GET | `/orders/{id:int}` | Read an owned/assigned order | 200 | 401, 403, 404 `ORDER_NOT_FOUND` |
| POST | `/orders` | Place an order as a customer (prices and totals are computed on the server) | 201 + `Location` | 400, 401, 403, 404, 409, 422 |
| PATCH | `/orders/{id:int}/status` | Change or cancel an order, subject to resource permissions | 200 | 400, 401, 403, 404, 409 |
| POST | `/orders/{orderId:int}/complaints` | Store an owned-order complaint and queue classification | 201 + `Location` | 400, 401, 403, 404, 429 |
| GET | `/orders/{orderId:int}/complaints/{complaintId:int}` | Read the complaint classification status (never its text) | 200 | 401, 403, 404, 429 |
| POST | `/lab/concurrency/counter/reset` | Reset the concurrency lab counter | 200 | 401, 403 |
| POST | `/lab/concurrency/counter/increment` | Atomically increment the concurrency lab counter | 200 | 401, 403 |
| GET | `/lab/concurrency/counter` | Read the concurrency lab counter | 200 | 401, 403 |
| GET | `/health` | Liveness alias | 200 | none |
| GET | `/health/live` | Process liveness | 200 | none |
| GET | `/health/ready` | Readiness | 200 | 503 if a hard dependency fails |

Realtime surface: the authenticated SignalR hub is `/hubs/orders` (outside the REST route table).

Query parameters: `/restaurants` takes `area`, `areas` (repeat the key), `maxFeeEtb`, `page` (default 1, max 10000) and `limit` (default 20, max 100). `/menu` takes `category` and `page`. `/restaurants/{id}/menu` takes `category`.

Every endpoint can also return 500 `INTERNAL_ERROR` from the global exception middleware (Day 58), with a trace id and no exception detail.
`200`, `201` and `204` are used distinctly: 200 returns data, 201 creates (with `Location`), and 204 (menu deletion, logout, and password change) succeeds with no body.
`/lab/*` routes are experiments from Days 51 to 54 and are not part of the API design.

### Response shapes

Every collection uses one envelope:

```json
{
  "data": [ { "id": 1, "name": "Abay Grill", "area": "Bole", "deliveryFeeEtb": 60 } ],
  "page": 1,
  "pageSize": 20,
  "total": 12
}
```

A single item is not wrapped. JSON is camelCase, nulls are omitted and enums are strings (`"status": "OutForDelivery"`). Restaurant results are ordered by name before paging, so page 2 never repeats a row from page 1.

### 404 versus an empty list

A restaurant that does not exist returns **404**: the client asked about something that is not there.
A restaurant that exists but has no items matching the filter returns **200 with an empty `data` array**: the answer is truthful and nothing failed.
Example: `GET /restaurants/2/menu?category=Dessert` returns `200` and `"data": []`; `GET /restaurants/9999/menu` returns `404`.

### Identifier or filter

| Segment | Kind | Where it lives |
|---|---|---|
| `/restaurants/{id}`, `/orders/{id}`, `/menu/{id}` | identifier (one specific thing) | path |
| `/restaurants/{id}/menu` | nested collection owned by the restaurant | path |
| `/orders/{id}/status` | sub-resource of the order | path |
| `area`, `areas`, `maxFeeEtb`, `category` | filter (changes which subset returns) | query |
| `page`, `limit` | paging (which slice returns) | query |

Nothing needed to move: every identifier was already in the path and every filter in the query.

### Verbs in paths

No path in the API contains a verb. The closest cases:

| Route | Problem | Rewrite 1 | Rewrite 2 | Rewrite 3 |
|---|---|---|---|---|
| `POST /lab/payment` (charges money) | the action hides behind a noun | `POST /payments` (the payment is a resource) | `POST /orders/{id}/payments` (nested under the order) | `POST /payments/charge` (named verb) |
| `GET /lab/receipt?totalEtb=` | a document built from a loose number | `GET /orders/{id}/receipt` | `GET /receipts/{id}` | `GET /receipts?orderId=` |

Chosen: `POST /payments` and `GET /orders/{id}/receipt`. A payment is a thing with an id, an amount and a result, so it is a resource. A receipt belongs to one order, so it is nested under it. Both stay under `/lab` until the capstone needs them.

### Design choices

- **Version:** in the path (`/api/v1`), for the whole API.
- **Unknown query parameters are ignored.** `?aera=Bole` returns all restaurants. This is friendlier and needs no code. The cost is that a client typo fails silently.
- **`limit` is capped at 100 and `page` at 10000.** A value above the cap returns 400, the same as `page=0`, rather than being clamped.
- **400 versus 422:** 400 means the request could not be read or a value is out of range. 422 means it was read fine but breaks a business rule (an item that is not on that restaurant's menu, or an order below the minimum).
- **DELETE is idempotent.** `DELETE /menu/{id}` returns 204 whether or not the item still exists: the state afterwards is the same, and a client that never saw the first response can safely retry.
- **Status updates use PATCH on `/orders/{id}/status`**, the preferred form for a state change, so no named-verb route exists.

### Error shape

Every error is ProblemDetails (RFC 7807) with an extra `code` for machines and a `traceId` that support can find in the log:

```json
{
  "type": "https://addiseats.et/errors/restaurant-not-found",
  "title": "Restaurant not found.",
  "status": 404,
  "detail": "Restaurant 9999 does not exist.",
  "instance": "/api/v1/restaurants/9999",
  "code": "RESTAURANT_NOT_FOUND",
  "traceId": "0HN7E2K4P1V3Q:00000001"
}
```

Validation errors also carry `errors`, a map from field name to messages.

### Error catalogue

| Code | Status | When | Message | How to produce it |
|---|---|---|---|---|
| `VALIDATION_FAILED` | 400 | A field is missing, unreadable or out of range (every failing field is reported at once) | One or more validation errors occurred. | `POST /orders` with `{}` |
| `RESTAURANT_NOT_FOUND` | 404 | The restaurant id does not exist | Restaurant {id} does not exist. | `GET /restaurants/9999` |
| `ORDER_NOT_FOUND` | 404 | The order id does not exist | Order {id} does not exist. | `GET /orders/99999` |
| `MENU_ITEM_NOT_FOUND` | 404 | The menu item id does not exist | Menu item {id} does not exist. | `GET /menu/9999` |
| `ROUTE_NOT_FOUND` | 404 | No route matches, for example a failed `:int` constraint | Not Found | `GET /restaurants/abc` |
| `ORDER_ALREADY_FINALIZED` | 409 | Changing an order that is Delivered or Cancelled | Order {id} is already {status}. | `PATCH /orders/{id}/status` twice |
| `RESTAURANT_CLOSED` | 409 | Ordering outside opening hours | {name} is closed right now. It opens at {time}. | `POST /orders` for restaurant 12 |
| `MENU_ITEM_NOT_IN_RESTAURANT` | 422 | An order line names an item that is not on that restaurant's menu | Menu item {id} is not on the menu of {name}. | `POST /orders` with item 7 for restaurant 1 |
| `AMOUNT_INVALID` | 422 | The food total is below the 100 ETB minimum | The minimum order is 100.00 ETB; this order is {x} ETB. | `POST /orders` with one Buna (40 ETB) |
| `PAYMENT_DECLINED` | 402 | The payment provider refused the charge (an exception, mapped by the middleware) | The payment was declined. | `POST /lab/payment` with 999999 |
| `INTERNAL_ERROR` | 500 | An unhandled exception; the message is generic and the detail is only in the log | An unexpected error occurred. | `GET /lab/errors/boom` |
| `FORBIDDEN` | 403 | A caller is known and not permitted | You are not permitted to do this. | not producible yet (needs authentication, Day 61) |

### Status code decisions

| Scenario | Status | Why |
|---|---|---|
| A search that returns no rows | 200 | The request worked and found nothing. A 404 would claim the endpoint does not exist. |
| Cancelling an order already delivered | 409 | The request is valid but clashes with the order's current state. |
| A request with a negative ETB total | 422 | It parses cleanly but breaks a business rule. |
| A valid token for a courier editing a menu | 403 | The caller is known and not permitted. |

### REST, GraphQL or gRPC

- **Public mobile API: REST.** It is cacheable, any client can call it, and the uniform interface needs no generated code. Field selection and paging keep mobile data use down.
- **Internal service-to-service call: gRPC.** Both ends are ours, so a contract-first generated client and compact binary messages are worth it; a public client would have to adopt the tooling, which is why it suits internal calls and not a public API.
- **Dashboard needing six resources on one screen: GraphQL.** One request returns exactly the fields the screen needs, instead of six round trips with fixed responses.

## Validation and error handling (Day 58)

### The five layers

| Layer | Question | Where it lives here | Status |
|---|---|---|---|
| 1. Route constraint | Could this URL ever be valid? | `{id:int}` on every id segment | 404 `ROUTE_NOT_FOUND` |
| 2. Model binding | Can the text become the declared types? | JSON body and query string binding | 400 `VALIDATION_FAILED` |
| 3. Data annotations | Is each field within its rules? | `Required`, `Range`, `StringLength`, `MinLength`, `MaxLength`, `EthiopianMobile`, `EtbAmount`, `IValidatableObject` on every request type | 400 `VALIDATION_FAILED` (all failures together) |
| 4. Business rules | Is this acceptable right now? | `OrderService.Place` and `UpdateStatus`, returned as `Result<Order>` (first failure only) | 404, 409, 422 |
| 5. Database constraints | Is the data still consistent? | none yet: storage is in memory | 500 if reached |

### POST /orders: every rejection point

```json
{
  "restaurantId": 1,          // 3. Range(1..)          4. must exist -> 404, must be open -> 409
  "area": "Bole",             // 3. Required, 2 to 60 characters
  "phone": "0911234567",      // 3. EthiopianMobile
  "isScheduled": false,       // 3. IValidatableObject: a time is required when true
  "scheduledFor": null,
  "items": [                  // 3. Required, 1 to 20 lines
    { "menuItemId": 1,        // 3. Range(1..)          4. must be on restaurant 1's menu -> 422
      "qty": 2 }              // 2. integer             3. 1 to 50
  ]
}
```

Computed on the server and never accepted from the client: each line's unit price, `subtotalEtb`, `deliveryFeeEtb` and `totalEtb`. A client that sends `"totalEtb": 1` has the field ignored, and the order is priced from the menu (restaurant 1: 2 x Doro Wat 450 + 1 Buna 40 + 60 delivery = 1000 ETB). The order stores each item's name and price at the moment of ordering.

### Results and exceptions

- **Expected failures are returned.** `IOrderService.Place` and `UpdateStatus` return `Result<Order>`. The service decides the status (a closed restaurant is a 409), and the controller only translates the error into ProblemDetails with `Fail(result.Error)`.
- **Unexpected failures are thrown.** `ExceptionHandlingMiddleware` is registered first in `Program.cs`. It logs the exception once with the trace id, then answers with ProblemDetails: `PaymentDeclinedException` becomes 402, anything unlisted becomes a generic 500. No exception message and no stack trace ever reaches the client, in any environment.
- **Lookups return `Result` too.** `GetById` on the restaurant, order and menu services returns `Result<T>` with a 404 error, so a missing resource and a broken rule are handled the same way. `MenuService.Create` still throws `ArgumentException` for a price at or below zero, as a last line of defence (layer 5): the `EtbAmount` attribute rejects it first, so a caller never reaches it.
- **Responses with no body** (a failed route constraint, a wrong verb) also get ProblemDetails with `code` and `traceId`, through `AddProblemDetails` and `UseStatusCodePages`.

### Phone numbers (EthiopianMobileAttribute)

Pattern `^(?:\+251|0)[79][0-9]{8}\z`. It uses `[0-9]` because `\d` also matches other scripts' digits, and `\z` because `$` allows a trailing newline.

| Number | Expected | Why |
|---|---|---|
| `0911234567` | accepted | Ethio Telecom, local form |
| `0711234567` | accepted | Safaricom Ethiopia, local form |
| `+251911234567` | accepted | Ethio Telecom, international form |
| `+251711234567` | accepted | Safaricom Ethiopia, international form |
| `0811234567` | rejected | 08 is not a mobile prefix |
| `091123456` | rejected | one digit short |
| `0911234abc` | rejected | letters |
| `+251811234567` | rejected | 8 is not a mobile prefix |

`Test-Api.ps1` posts each of these and checks the result.

### Amounts (EtbAmountAttribute)

A decimal, above zero, with at most two decimal places. `480.505` is rejected with "Use at most two decimal places"; `480.50` is accepted; `0` and `-5` are rejected with "The amount must be above zero". Applied to `CreateMenuItemRequest.PriceEtb` and to the lab payment amount.

### Why a cross-field rule cannot be a property attribute

An attribute sees only the one value it is placed on, so it cannot read a sibling property; `IValidatableObject` receives the whole model, which is what "a scheduled order needs a time" requires. It also runs only after every attribute has passed.

### Recorded responses

`Record-Errors.ps1` produces every catalogue code from a real request and writes the full response bodies to `docs/error-responses.md`.

## Notifications (Day 65)

Placing an order raises `OrderPlaced`; `OrderService` does not depend on email or SMS.
A hosted worker reads the event and dispatches independent notification channels.

| Event raised by the API | Customer | Restaurant | Courier |
|---|---|---|---|
| Order placed | Email + SMS | Email | — |
| Order accepted (`Preparing`) | SMS | — | — |
| Courier assigned | SMS | — | SMS |
| Out for delivery | SMS | — | — |
| Order cancelled | Email | Email | SMS if assigned |

- `IEmailSender` has a file-based `FileEmailSender` for safe development output.
- `IEmailTemplateRenderer` produces matching HTML and plain-text order-confirmed bodies.
- `INotificationChannel` provides an email channel and an SMS channel. The order-placed, accepted, courier-assigned, out-for-delivery, and cancelled events are handled independently.
- Notifications are queued in the bounded in-memory Day 68 worker; graceful shutdown drains queued work, but a crash or forced termination can lose it.
- User-controlled values are HTML-encoded before HTML substitution and subject/control characters are stripped.
- Amounts use `N2` and ETB; placed times are converted to `Africa/Addis_Ababa`.
- Transient sends retry at 1, 2, 4, and 8 seconds with a five-attempt cap; non-retryable 4xx responses go directly to the dead-letter table.
- Idempotency keys are hashed into deterministic output filenames, so retrying or replaying an event does not create a second development message.
- Development output and the JSON-lines dead-letter table are written to `outbox/`, which is gitignored. Seed addresses use `example.com`.
- `GET /api/v1/notifications/preferences` reads preferences; `PUT /api/v1/notifications/preferences/CourierAssigned` updates them. The current courier-assignment event uses SMS. Order receipts, status changes, and cancellations remain mandatory.
- `AddisEats.Api.Tests` covers HTML escaping, Addis/ETB formatting, transient timeout retry, the five-attempt ceiling, persisted dead letters, preference enforcement, and stable idempotent output.
- The implemented order-confirmed SMS sample is 65 ASCII characters (one GSM-7 segment); Amharic typically uses UCS-2 and its single-segment limit is 70 characters.
- Day 65 exercises covered: the event matrix; both-body email messages and file sender; external HTML/text templates; HTML escaping; Addis/ETB formatting; timeout retries/idempotency; event-driven order notifications; and SMS segment length.

See `docs/notification-matrix.md` for the detailed matrix and SMS segment-length note.

## Live order status (Day 66)

`/hubs/orders` is a public application surface secured with `[Authorize]`. Browser clients pass the short-lived access token through SignalR's `accessTokenFactory`; JWT bearer validation reads `access_token` from the query string only for paths under `/hubs`. Query-string tokens are credentials: do not log full URLs, and keep the allowed CORS origins restricted to the frontend.

Clients invoke `Watch(orderId)` to subscribe. The hub loads the order and calls the existing `OrderOperations.Read` resource handler before adding the connection to `order-{id}`. Missing and unauthorized orders both produce `HubException("Not permitted.")`; a rejected caller is never added to the group.

The server sends the `OrderStatusChanged` event with only an `OrderStatusUpdate` DTO (`orderId` and `status`), never an entity or personal details. It pushes status changes to the hub before the best-effort SMS attempt; the database remains the source of truth and SMS/email remain the delivery path for disconnected customers.

The browser connection should use `withAutomaticReconnect([0, 2000, 5000, 10000])`. Reconnect creates a new connection id, so it must invoke `Watch(orderId)` again and fetch `GET /api/v1/orders/{id}` with the bearer header to reconcile missed updates. Stop the connection when the tracking view unmounts. For example:

```javascript
const ORDER_STATUS_CHANGED = "OrderStatusChanged";
const connection = new signalR.HubConnectionBuilder()
  .withUrl(`${apiBase}/hubs/orders`, {
    accessTokenFactory: () => getAccessToken()
  })
  .withAutomaticReconnect([0, 2000, 5000, 10000])
  .build();

connection.on(ORDER_STATUS_CHANGED, update => setStatus(update.status));
connection.onreconnected(async () => {
  await connection.invoke("Watch", orderId);
  await refreshOrderFromHttp(orderId);
});

await connection.start();
await connection.invoke("Watch", orderId);
```

The Day 66 security check is covered by `OrderHubTests`: a second customer attempting `Watch(91)` receives `HubException("Not permitted.")` and is not added to the order group. Module 3 frontend files are intentionally unchanged.

This exercise runs one API instance and needs no backplane. With two instances, an order's socket may be connected to server A while server B handles the status update; B cannot reach A's local connection/group, so updates are intermittently missed.

The fix is a SignalR backplane such as Redis, or Azure SignalR Service, which fans out messages across instances. Sticky sessions are an alternative with operational trade-offs.

## Design

```
AddisEats.Api/
  Controllers/  Read the request, delegate, return a status code. No business rules.
  Services/     IRestaurantService, IRestaurantMenuService and their implementations.
  Models/       Entities (Restaurant, RestaurantMenuItem) and Models/Dtos (what HTTP sees).
  Data/         InMemoryDb and SeedData: 12 restaurants in 4 areas, 6 menu items each.
  Program.cs    Wiring only: service registration and the middleware pipeline.
```

- Controllers return DTOs, never entities. `OwnerPhone` and `CommissionRate` never leave the server.
- Services are registered **scoped**. The data lives in `InMemoryDb`, a **singleton**, because a scoped service is rebuilt on every request.
- CORS allows `http://localhost:3000` and `http://localhost:5173` (`app.UseCors` runs before `MapControllers`).
- `AddisEats.Api.http` holds saved requests, including the 404, 422, constraint-failure and empty-menu cases.

## Earlier days (Day 54)

| Method | Path | Success | Failure |
|---|---|---|---|
| GET | `/api/v1/menu?category=&page=&pageSize=` | 200 | 400 |
| GET | `/api/v1/menu/{id}` | 200 | 404 |
| POST | `/api/v1/menu` | 201 with `Location` header | 400 (invalid restaurant or menu fields), 401, 403 |
| GET | `/api/v1/health` | 200 | none |

The `/api/v1/lab/*` endpoints are Day 54 experiments (lifetimes, payment providers, options, DI errors, middleware order). Notes are in `docs/`.

`bin/` and `obj/` are excluded by `.gitignore`.

## Request pipeline (Day 59)

| # | Line in `Program.cs` | Why it sits here |
|---|---|---|
| 1 | `ExceptionHandlingMiddleware` | Outermost, so it can catch failures from everything below |
| 2 | `CorrelationIdMiddleware` | The id must exist before anything logs |
| 3 | `RequestTimingMiddleware` | Early, so it measures nearly the whole pipeline; after 2, so its line carries the id |
| 4 | `UseStatusCodePages` | Gives empty 401/404/405/415 responses a ProblemDetails body |
| 5 | Swagger (Development only) | Answers `/swagger` and stops |
| 6 | `UseHttpsRedirection` | Redirects before the request is processed further |
| 7 | `UseCors("frontend")` | Before routing and auth, so preflight `OPTIONS` requests are answered |
| 8 | `Map("/admin")` | A separate branch: API key check, then a terminal response |
| 9 | `UseRouting` | Selects the endpoint without running it |
| 10 | `UseRateLimiter` (commented, Day 63) | After routing, so limits can differ per endpoint |
| 11 | `UseAuthentication` | Establishes who the caller is |
| 12 | `UseAuthorization` | Decides whether that caller may proceed |
| 13 | `MapControllers` | Terminal: runs the action |

Lines 11 and 12 are active, not commented as on the reading sheet, because `/api/v1/lab/secret` already has `[Authorize]`.
With them commented out, that route returned **500**: "contains authorization metadata, but a middleware was not found that supports authorization".

### Log output: correct order

`GET /api/v1/restaurants/1` with `X-Correlation-Id: bole-123` (scope noise trimmed):

```text
info: AuditActionFilter => CorrelationId:bole-123 => Audit: RestaurantsController.GetOne args: id=1
info: RequestTimingMiddleware => CorrelationId:bole-123 GET /api/v1/restaurants/1 -> 200 in 28ms
```

### Log output: `UseAuthorization` moved above `UseAuthentication`

`GET /api/v1/lab/secret` with a valid `X-Demo-User: almaz` returned **401 Unauthorized** (normally 200):

```text
info: DefaultAuthorizationService => Authorization failed. These requirements were not met:
      DenyAnonymousAuthorizationRequirement: Requires an authenticated user.
info: DemoAuthHandler => AuthenticationScheme: Demo was challenged.
info: RequestTimingMiddleware => GET /api/v1/lab/secret -> 401 in 22ms
```

### Scoped service in a middleware constructor (lab, not kept in the code)

A scoped `RequestHolder` stored the query string, waited 2 seconds, then wrote it back. Two requests, 0.5 s apart:

| Injected through | Environment | Result |
|---|---|---|
| Constructor | Development | Startup crash: `Cannot resolve scoped service 'RequestHolder' from root provider` |
| Constructor | Production | `asked ?almaz, holder says ?dawit`: both requests shared one instance |
| `InvokeAsync` | Both | Each request read its own value from its own instance |

Development catches the mistake because it validates scopes. Production does not by default.

### Why the audit is a filter

It needs the selected action's name and its bound arguments, which middleware does not get from model binding. Only numbers, flags and enums are written; text and request bodies are not.

## Logging policy (Day 60)

Every log call uses a message template with named placeholders. One request line per request, with a correlation id.

| Event | Level |
|---|---|
| Request completed | Information |
| Request over 1 second | Warning |
| Order placed or status changed | Information |
| Validation or business rule rejected a request | Information |
| Payment declined | Warning |
| Payment provider unreachable (no real provider yet) | Error |
| Unhandled exception | Error |
| Database unreachable (no database yet) | Critical |

**Never logged:** passwords, tokens, API keys, phone numbers, addresses, request bodies, connection strings, payment details.

## Error catalogue

Clients must switch on `code`, not on the message.

| Status | Code | Meaning |
|---|---|---|
| 400 | `VALIDATION_FAILED` | A field or query value is invalid |
| 401 | `API_KEY_REQUIRED` | `/admin` without the right key |
| 401 | `HTTP_ERROR` | No `X-Demo-User` on a protected route |
| 402 | `PAYMENT_DECLINED` | The provider refused the charge |
| 403 | `FORBIDDEN` | Not permitted |
| 404 | `RESTAURANT_NOT_FOUND`, `ORDER_NOT_FOUND`, `MENU_ITEM_NOT_FOUND` | No such item |
| 404 | `ROUTE_NOT_FOUND` | No such route |
| 405 | `METHOD_NOT_ALLOWED` | Wrong verb |
| 409 | `RESTAURANT_CLOSED` | Not open now |
| 409 | `ORDER_ALREADY_FINALIZED` | Delivered or cancelled |
| 415 | `UNSUPPORTED_MEDIA_TYPE` | The body is not JSON |
| 422 | `MENU_ITEM_NOT_IN_RESTAURANT`, `AMOUNT_INVALID` | A business rule failed |
| 500 | `INTERNAL_ERROR` | Unexpected failure; quote the `traceId` |

## Logging exercises

**Volume for one `POST /api/v1/orders`:** 4 lines at Information, 6 with `AddisEats` at Debug (adds the authentication check and the delivery fee).

**How the correlation id reaches `OrderService`:** `CorrelationIdMiddleware` opens a log scope before calling the next component, so every line written inside that call inherits it.

**Personal data audit:**

| Found | Fix |
|---|---|
| The audit filter wrote the whole order request, including `area` | It now writes only numbers, flags and enums |
| A caller could put any text, such as a phone number with `+`, in `X-Correlation-Id` | Only letters, digits, `-` and `_` are accepted. A digits-only value still passes |
| The unhandled exception log includes the exception message | Kept for debugging; never put personal data or secrets in exception messages |

## API specification

## Degradation matrix (Week 14)

| Dependency | Required for core order placement? | Failure behavior | User-visible result |
|---|---:|---|---|
| Mail server / email provider | No | File-backed email sender writes to `outbox` locally; provider/network failure is isolated by the notification worker | Order succeeds; notification may appear in dead letters or outbox |
| AI provider | No | `DisabledAiClient` or hosted-client failure produces the `Fallback`/`Other` complaint classification | Order and complaint remain usable; classification is visibly fallback |
| File storage | No | Local storage handles uploads; storage exceptions are handled only by photo/upload operations | Ordering succeeds; photo operations report a storage error |
| In-memory order/menu database | Yes | Startup/runtime hard dependency for the process | Readiness and order/menu operations are not reliable if unavailable |
| JWT configuration | Yes | Startup options validation refuses to start for missing or invalid required keys | Application is unavailable until configuration is corrected |
| SignalR status hub | No | Live status send failure is logged and notification processing continues | REST order status still works |
| SMS outbox | No | File-backed SMS failure/dead-letter behavior is isolated | Order succeeds; SMS delivery is visibly degraded |

The mail, AI, file and SMS dependencies must not block placing an order.

## Health endpoints

- `GET /api/v1/health` and `GET /api/v1/health/live`: liveness aliases. They answer whether the process is running.
- `GET /api/v1/health/ready`: readiness. It reports application readiness but does not probe mail, AI, file, SMS or other optional dependencies.

Use liveness for process restart decisions and readiness for traffic routing.

## Fresh-clone setup

From a clean repository clone:

```powershell
cd <repo>\AddisEats.Api
dotnet restore
dotnet build
dotnet test ..\AddisEats.Api.Tests
dotnet run --launch-profile http
```

Then run the Newman suite from a second terminal using the README commands above. The app
uses development configuration and the local in-memory store; no external database is required.

## Known limitations

- The database is process-local and not durable. Restarting the app resets restaurants, menu changes and orders.
- Email and SMS are file-backed development implementations, not production providers.
- The AI provider is opt-in and disabled by default.
- File storage is local filesystem storage, not durable object storage.
- The bounded background queue is process-local and not durable across crashes.
- The checked-in signing key is development-only. Production must supply a long secret through a secret store.
- `/lab/*` routes are exercises and are not part of the stable public API.
- Courier assignment is implemented, but no general production courier dispatch workflow exists.

With the API running, from `AddisEats.Api`:

```powershell
New-Item -ItemType Directory -Force docs
curl.exe http://localhost:5190/swagger/v1/swagger.json -o docs/openapi.json
```

Use the `http` launch profile (`dotnet run --launch-profile http`) so the request is not redirected to HTTPS.

[API data contract](../docs/api-standard.md)
[Schema design](../docs/schema-design.md)