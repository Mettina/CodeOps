# Addis Eats API – Endpoint Design

**Project:** Addis Eats  
**Module:** 4 – Backend Track  
**Day:** 51  
**API Version:** v1

## API Endpoint Table

| # | Method | Endpoint | Purpose | Success Code | Failure Code |
|---|---|---|---|---|---|
| 1 | GET | `/api/v1/restaurants` | Retrieve all restaurants with optional area filtering and pagination. | 200 OK | 400 Bad Request |
| 2 | GET | `/api/v1/restaurants/{id}` | Retrieve details of a specific restaurant. | 200 OK | 404 Not Found |
| 3 | POST | `/api/v1/restaurants` | Create a new restaurant. | 201 Created | 400 Bad Request |
| 4 | PATCH | `/api/v1/restaurants/{id}` | Update restaurant information. | 200 OK | 404 Not Found |
| 5 | GET | `/api/v1/restaurants/{id}/menu` | Retrieve menu items belonging to a restaurant. | 200 OK | 404 Not Found |
| 6 | GET | `/api/v1/menu-items/{id}` | Retrieve details of a specific menu item. | 200 OK | 404 Not Found |
| 7 | POST | `/api/v1/orders` | Create a new customer order. | 201 Created | 422 Unprocessable Content |
| 8 | GET | `/api/v1/orders` | Retrieve all orders with optional status and date filters. | 200 OK | 400 Bad Request |
| 9 | GET | `/api/v1/orders/{id}` | Retrieve details of a specific order. | 200 OK | 404 Not Found |
| 10 | PATCH | `/api/v1/orders/{id}/status` | Update the status of an order. | 200 OK | 409 Conflict |
| 11 | DELETE | `/api/v1/orders/{id}` | Cancel an existing order. | 204 No Content | 409 Conflict |
| 12 | POST | `/api/v1/payments/telebirr` | Initiate a payment for an order using TeleBirr. | 201 Created | 422 Unprocessable Content |
| 13 | GET | `/api/v1/payments/{id}` | Retrieve payment details and payment status. | 200 OK | 404 Not Found |
| 14 | POST | `/api/v1/auth/register` | Register a new user account. | 201 Created | 409 Conflict |
| 15 | POST | `/api/v1/auth/login` | Authenticate a user and generate an access token. | 200 OK | 401 Unauthorized |
| 16 | POST | `/api/v1/auth/logout` | Log out the authenticated user and invalidate the session or token. | 204 No Content | 401 Unauthorized |
| 17 | POST | `/api/v1/menu-items/{id}/photo` | Upload or replace a menu photo owned by the verified restaurant. | 201 Created | 400/403/404/413 |
| 18 | GET | `/api/v1/menu-items/{id}/photo` | Retrieve a public menu photo. | 200 OK | 404 Not Found |
| 19 | PUT | `/api/v1/orders/{id}/courier` | Assign a courier to an order owned by the verified restaurant. | 200 OK | 400/403/404/409 |
| 20 | POST | `/api/v1/orders/{id}/confirmation-photo` | Upload or replace an assigned courier's private delivery confirmation. | 201 Created | 400/403/404/413 |
| 21 | GET | `/api/v1/orders/{id}/confirmation-photo` | Retrieve a confirmation photo after order authorization. | 200 OK | 401/403/404 |
| 22 | GET | `/api/v1/notifications/preferences` | Read the authenticated user's notification preferences. | 200 OK | 401 Unauthorized |
| 23 | PUT | `/api/v1/notifications/preferences/{kind}` | Set email/SMS preferences for configurable notification kinds. | 200 OK | 400/401 |
| 24 | POST | `/api/v1/orders/{orderId}/complaints` | Store complaint for the owning customer and queue asynchronous classification. | 201 Created | 400/401/403/404/429 |
| 25 | GET | `/api/v1/orders/{orderId}/complaints/{complaintId}` | Read classification status without exposing complaint text. | 200 OK | 401/403/404/429 |

## API Design Notes

- All endpoints use the `/api/v1` version prefix.
- Collection names use plural nouns.
- Identifiers are included in the URL path.
- Filtering, sorting, and pagination use query parameters.
- HTTP methods describe the action instead of using verbs in endpoint paths.
- POST requests return `201 Created` when a new resource is created.
- Error responses use appropriate HTTP status codes.
- Authentication is required for protected operations.

## Conclusion

The Addis Eats API follows RESTful design principles. These endpoints define the communication contract between the frontend and backend and will guide the implementation of the system throughout Module 4.