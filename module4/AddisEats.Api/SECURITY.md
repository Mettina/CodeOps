# Addis Eats Security Pass

## Threat-model answers

1. **Anonymous access:** Public endpoints are limited to health, public restaurant/menu reads, authentication, and payment/restaurant/ambiguity lab routes. Mutation and order endpoints require authentication; lab endpoints are development exercises and must not be exposed in production.
2. **Wrong token:** Customer, restaurant, and courier tokens are constrained by role policies and resource authorization handlers. A restaurant or courier cannot perform another role's operations and receives 403, while missing or invalid authentication receives 401.
3. **Changed object id:** Order resource handlers verify ownership and assignment before reads or updates. Cross-customer and other-restaurant operations are denied with 403.
4. **Extra fields:** Request DTOs are allow-lists. Registration no longer accepts or honors role, order bodies cannot set customer id or total, and menu DTOs do not bind ownership or money fields beyond server-owned calculations.
5. **Excessive input:** Request bodies are limited to 2 MB, order item collections are capped at 20, area filter lists at 10, quantities at 50, and query page sizes at 100.
6. **Error disclosure:** Responses use ProblemDetails and trace ids. Stack traces, exception messages, table names, and personal values are omitted from responses and validation logs only expose field names.

## OWASP API Security Top 10 (2023) assessment

1. Broken object level authorization: exposed if a resource handler is missed; all owned order and menu resources are checked.
2. Broken authentication: mitigated by hashed passwords, signed short-lived tokens, refresh rotation, and no-user-enumeration login messages.
3. Broken object property level authorization: mitigated by DTO allow-lists and response DTOs.
4. Unrestricted resource consumption: request body, collection, page, and per-endpoint rate limits are in place.
5. Broken function level authorization: mitigated by role policies and FallbackPolicy.
6. Unrestricted access to business flows: order creation is authenticated and rate limited; production business automation should use further replay and idempotency controls.
7. Server-side request forgery: no caller-selected server fetches are implemented.
8. Security misconfiguration: development-only Swagger, named CORS origins, HSTS, HTTPS, security headers, and Server-header suppression are configured.
9. Improper inventory management: only the /api/v1 routes are in the current application; old or experimental lab routes require production removal.
10. Unsafe consumption of third-party APIs: external AI classification is disabled by default, uses a fixed configured Gemini endpoint and bounded request timeout/retries, validates the returned category, and falls back to `Other` without failing complaint submission. Provider credentials belong in user-secrets or deployment environment variables; prompts and provider response bodies are never logged.

## Defensive configuration

- CORS reads named origins from configuration and differs in development and production.
- HSTS is enabled outside development.
- Kestrel rejects request bodies larger than 2 MB and suppresses the Server header.
- Security headers are `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: no-referrer`, and `Content-Security-Policy: default-src 'none'`.
- Auth requests are limited to 5 per minute per IP and order requests to 10 per minute per authenticated subject.
- 429 responses include `Retry-After: 60`.
- JWT and admin secrets are stored outside source control through development user secrets or production environment variables.
- Menu and delivery-confirmation photos are validated by size, extension, declared media type, and file signature.
- Uploaded files use generated GUID names and are stored outside the project and web root in `../AddisEats.Api.Uploads/`, which is ignored by git.
- Menu photos are public and cacheable; confirmation photos are only served after order authorization and use `Cache-Control: private, no-store`.
- `OrderHub.Watch` authorizes each order with the shared `OrderOperations.Read` resource handler before joining its group; missing and unauthorized orders return the same `HubException`.
- Hub payloads contain only the order id and changed status; they never contain tokens, entities, phone numbers, addresses, totals, or other personal data.
- Complaint creation and status reads are restricted to the owning customer. Responses omit complaint text. Before optional AI processing, common Ethiopian phone-number and explicit/street-address patterns are redacted; this free-text detection is heuristic and cannot guarantee removal of all personal details. AI is off by default, and tests never contact Gemini.

## Hostile request evidence

Use the requests in `AddisEats.Api.http` under Security exercises:

- Registration with `role: "Restaurant"` creates only a Customer.
- Order creation with `customerId` or `totalEtb` ignores both fields and calculates totals server-side.
- Cross-customer and wrong-role requests remain denied.
- An over-2-MB body is rejected with 413.
- The sixth auth attempt in one minute is rejected with 429 and Retry-After.
