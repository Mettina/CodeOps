# Exercise 6: Trace the conversions
Endpoint: POST /api/v1/orders

## 1. Receive raw bytes
Where: Kestrel, then OrdersController.Create
Conversion: UTF-8 bytes on the network -> request body stream
Silent break: a client using the wrong encoding garbles Amharic text in "area".

## 2. Deserialize
Where: [FromBody] CreateOrderRequest
Conversion: JSON -> CreateOrderRequest object
Silent break: unknown fields such as "totalEtb" are ignored without an error.

## 3. Validate
Where: attributes and Validate() in CreateOrderRequest.cs
Conversion: none (the same object is checked)
Silent break: the same menuItemId on two lines gets around the limit of 50 per dish.

## 4. Normalise
Where: missing in my API
Conversion: should be 0911234567 -> +251911234567
Silent break: one customer is stored under two phone formats.

## 5. Map to a domain type
Where: OrderService.PlaceAsync
Conversion: OrderLineRequest -> OrderLine, using menu names and prices
Silent break: "scheduledFor" without a Z has no time zone, so it can be read 3 hours wrong.

## 6. Execute the use case
Where: OrderService.PlaceAsync
Conversion: UTC clock -> Addis time (+3) for opening hours; lines -> decimal subtotal
Silent break: without the +3, open restaurants would be treated as closed at some hours.

## 7. Persist
Where: OrderStore.Add
Conversion: values -> Order object in an in-memory list (no database yet)
Silent break: every order disappears when the API restarts.

## 8. Serialize the response
Where: order.ToDto() and CreatedAtAction
Conversion: Order -> OrderDto -> UTF-8 JSON, status 201
Silent break: a null "scheduledFor" is left out entirely, so null and absent look the same.

## Differences from the canonical forms
- Money is decimal ETB, not integer santim.
- No currency field is returned.
- Phone numbers are not normalised.
- Validation errors return 400; the reading sheet asks for 422.