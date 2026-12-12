-Day 58: Validation & Error Handling

Status key: DONE = in the code and README. RUN = you run it and fill in what you saw (I could not run .NET here).

Exe 1: Annotate CreateOrderRequest
DONE. Models/CreateOrderRequest.cs: Required, Range, StringLength, MinLength and MaxLength, each with its own message.
RUN: POST /orders with { }  ->  every invalid field is listed together: ____
Commit: day58 ex1 annotate order request

Exe 2: EthiopianMobileAttribute
DONE. Validation/EthiopianMobileAttribute.cs. Test-Api.ps1 posts the eight numbers.
RUN: results as printed by the "Phone numbers" section of Test-Api.ps1: ____ of 8 as expected
Commit: day58 ex2 ethiopian mobile attribute

Exe 3: EtbAmountAttribute
DONE. Validation/EtbAmountAttribute.cs, applied to CreateMenuItemRequest.PriceEtb.
RUN: 480.505 -> ____ (expected 400)    480.50 -> ____ (expected 201)
Commit: day58 ex3 etb amount attribute

Exe 4: IValidatableObject
DONE. CreateOrderRequest.Validate: a scheduled order needs scheduledFor.
One line: an attribute only sees its own property's value, so it cannot read a sibling; IValidatableObject sees the whole model.
RUN: isScheduled true without a time -> ____ (expected 400)
Commit: day58 ex4 cross-field rule

Exe 5: Result<T> and Error
DONE. Common/Result.cs. IOrderService.Place and UpdateStatus return Result<Order>.
Place returns five catalogue codes: RESTAURANT_NOT_FOUND, RESTAURANT_CLOSED, MENU_ITEM_NOT_IN_RESTAURANT, AMOUNT_INVALID (plus UpdateStatus: ORDER_NOT_FOUND, ORDER_ALREADY_FINALIZED).
Lookups (GetById) also return Result<T>. DELETE /menu/{id} returns 204 (Day 57: 200, 201 and 204 used distinctly).
Commit: day58 ex5 result type

Exe 6: Server-computed totals
DONE. The request type has no total; OrderService prices every line from the menu.
RUN: POST /orders with "totalEtb": 1 added  ->  order totalEtb is ____ (expected 1000, the field is ignored)
Commit: day58 ex6 server-side money

Exe 7: Exception middleware
DONE. Middleware/ExceptionHandlingMiddleware.cs, registered first in Program.cs. GET /lab/errors/boom throws on purpose.
RUN: GET /lab/errors/boom -> status ____ (expected 500), has traceId: ____, contains exception text: ____ (expected no)
Commit: day58 ex7 exception middleware

Exe 8: Every catalogue code from a real request
DONE. Record-Errors.ps1 writes docs/error-responses.md. Eleven codes are producible; FORBIDDEN needs authentication (Day 61).
RUN: powershell -ExecutionPolicy Bypass -File .\Record-Errors.ps1  (fresh app), then commit docs/error-responses.md
Commit: day58 ex8 recorded error responses
