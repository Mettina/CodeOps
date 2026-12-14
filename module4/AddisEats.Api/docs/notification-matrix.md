# Addis Eats notification matrix

| Event raised by the API | Customer | Restaurant | Courier |
|---|---|---|---|
| Order placed | Email + SMS | Email | — |
| Order accepted (`Preparing`) | SMS | — | — |
| Courier assigned | SMS | — | SMS |
| Out for delivery | SMS | — | — |
| Order cancelled | Email | Email | SMS if assigned |

Order placement, status, and cancellation events are raised by the order service and
handled in the background. The email and SMS channels are independent. `CourierAssigned`
delivery can be disabled per user; order receipts, status updates, and cancellations
are transactional and are not disabled by preferences. Development sends and the
JSON-lines dead-letter table are written under the gitignored `outbox/` folder.

## SMS example and encoding

`Addis Eats: order AE-2026-0091 confirmed. Abay Grill, 510.00 ETB.` is 65 ASCII
characters (one GSM-7 segment). Amharic characters generally require UCS-2, reducing
the single-segment limit to 70 characters; longer messages are split and billed as
multiple segments, so translated messages need their own length check.
