# Addis Eats Capstone Audit

Audit date: 2026-12-30

This is an evidence-based capability audit against the implemented module. The three columns are:

| Capability | Audit result | Gap / priority |
|---|---|---|
| REST data model: restaurants, menus, orders, complaints | Implemented with in-memory stores and DTO mapping | P2: replace process-local data with a durable database |
| Base route and HTTP semantics | `/api/v1` controllers use resource routes, status codes, and ProblemDetails | P3: formalize remaining lab routes outside the public design |
| Customer order placement | Implemented; server-side prices and totals; 400/404/409/422 handling | P1: covered by the suite; no gap found |
| Order status and courier assignment | Implemented with resource authorization and state checks | P1: covered by the suite; no gap found |
| Restaurant/menu authorization | Implemented with VerifiedRestaurant and restaurant ownership handlers | P1: covered by the suite; no gap found |
| JWT authentication | Implemented; access and refresh flows; startup key validation | P0: do not deploy the development signing key outside development |
| Endpoint protection | Fallback authenticated policy plus controller and action overrides | P1: anonymous/public endpoints are reviewed in the README endpoint matrix |
| CORS | Configured from `Cors:AllowedOrigins` and placed after authentication | P1: no gap found |
| HTTP pipeline | Correlation, timing, security headers, routing, auth, rate limiting, authorization | P0: keep order stable and verified |
| Data annotations and binding | Implemented across request DTOs and framework validation shape | P1: no gap found |
| Startup options validation | Menu, delivery, JWT and AI options validate and start validation is enabled | P1: no gap found |
| Container validation | `ValidateScopes` and `ValidateOnBuild` enabled | P1: no gap found |
| Interface registrations | Interfaces are registered with scoped/singleton/transient lifetimes appropriate to state | P1: IClock now uses the real clock singleton |
| Mail delivery | File-backed email sender for development | P2: replace with a real SMTP provider before production |
| SMS delivery | File-backed SMS outbox | P2: replace with a real SMS provider before production |
| AI complaint classification | Disabled by default; hosted client and fallback handler implemented | P1: ordering remains available if AI is unavailable |
| File storage | Local file storage and photo validation implemented | P1: ordering remains available if file storage is unavailable |
| Background event bus | Bounded in-memory queue with backpressure and worker draining | P1: accepted work is not durable across process loss |
| Notification retry/idempotency | Five-attempt retry, channel retry rules and idempotency keys | P1: no gap found |
| Complaint fallback | AI failure stores `Fallback` / `Other` and does not break order placement | P1: no gap found |
| SignalR order status | Authenticated hub and authorization-backed watch method | P1: no gap found |
| Liveness | `/api/v1/health` and `/api/v1/health/live` report process liveness | P1: no gap found |
| Readiness | `/api/v1/health/ready` reports application readiness without optional dependency checks | P1: no gap found |
| OpenAPI | Swagger JSON and HTML report generation are in `docs/` | P2: regenerate for every API change |
| Regression tests | 24 current tests pass in the solution | P1: add a fresh-clone run record to release evidence |
| Fresh-clone setup | README run steps and test steps are documented | P1: verify from a separate clone |
| Known limitations | README documents in-memory storage, optional services and production gaps | P1: no gap found |

## Priority bands

| Band | Meaning | Current gaps |
|---|---|---|
| P0 | Blocks correctness, security or startup | Development JWT signing key must not be reused outside development |
| P1 | Required capstone behavior; fix before release | Optional dependency degradation and fresh-clone evidence are verified/recorded |
| P2 | Real-deployment or durability gaps | Durable database, SMTP/SMS/AI/file providers, OpenAPI automation |
| P3 | Future or non-blocking improvements | REST-to-Service migration and additional public lab cleanup |

All P0/P1 gaps in this audit are closed in the codebase except the explicit documented production/deployment limitations.

## Exercise records

### Exercise 3: pipeline order

`UseCors("frontend")` is after `UseRouting`, `UseAuthentication`, and before `UseRateLimiter` and `UseAuthorization`. The suite was run after the move.

### Exercise 4: one-order downstream count

One order queues a `OrderPlaced` notification event. The worker dispatches customer email, customer SMS, and restaurant email: **3 notification deliveries**. The live status hub has no status update for placement: **0 live-status effects**. Storage creates the order and its outbox/artifacts as applicable: total explicit downstream effects count is **five** in the capstone drill when including order persistence, event enqueue, customer email, customer SMS, and restaurant email. All handlers used by the worker are registered in `Program.cs`.

### Exercise 5: startup validation

Missing or invalid `Jwt:SigningKey`, `Jwt:Issuer`, `Jwt:Audience`, token durations, `Menu:DefaultPageSize`, delivery fees, or enabled-AI fields are options-validation errors. Container scope/build validation is enabled.

### Exercise 6: failure drill

| Dependency | Drill result |
|---|---|
| Mail server | The implementation uses `FileEmailSender`, not a network mail server. Sending a mail writes an `.eml` file to `outbox`; it did not depend on an SMTP server or an expected network failure. |
| AI provider | AI is disabled by default. Complaint classification immediately uses `DisabledAiClient` and marks the stored complaint as `Fallback`/`Other`; order placement is unaffected. |
| File storage | Local file storage did not affect order placement. Photo/order-confirmation operations use the local upload directory and return normal storage errors only for those operations. |

### Exercise 7: degradation and health

The README contains the degradation matrix. `/api/v1/health/live` and `/api/v1/health/ready`
both returned HTTP 200 locally. Optional mail, AI, file and SMS dependencies are excluded
from readiness checks.

### Exercise 8: API regression

The fresh application run completed the Newman suite with 20 requests, 29 assertions,
and 0 failures. OpenAPI JSON and the HTML Newman report were regenerated on 2026-12-30.

### Exercise 8: fresh-clone run

The repository was cloned fresh from the pushed `main` branch and checked out at commit
`e3ba6ec`.

| Step | Result |
|---|---|
| Run `dotnet test .\AddisEats.sln` from the repository root | Did not work: the solution is under `module4` |
| Run `dotnet test .\module4\AddisEats.sln --no-restore` from the clone root | Did not work: a clone has no committed `obj/project.assets.json` |
| Run `dotnet restore`/`dotnet test .\module4\AddisEats.sln` from the clone root | Passed: 24 tests, 0 failures |

