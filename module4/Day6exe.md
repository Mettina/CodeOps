Day 56: Routing & Controllers

Status key: DONE = in the code. RUN = you must run it and fill in what you saw (I could not run .NET here).

Exe 1: :int constraints on every id segment
DONE. RestaurantsController: {id:int} and {id:int}/menu. OrdersController: {id:int} and {id:int}/status. MenuController: {id:int}.
RUN: GET /api/v1/restaurants/abc  ->  Observed status: ____  (expected 404, no route matched)

Exe 2: Rename a route parameter
RUN: change GetOne(int id) to GetOne(int restaurantId) with the template still "{id:int}", call GET /api/v1/restaurants/3.
Observed: ____  (expected: restaurantId is 0, so the lookup fails and you get 404 for a restaurant that exists)
Why it is not a compile error: the route template is just a string inside an attribute, and the name match happens at run time, so the compiler cannot check it.
Then rename it back.

Exe 3: RestaurantQuery
DONE. Models/RestaurantQuery.cs, bound with [FromQuery], passed to IRestaurantService.Search and CountAll unchanged.

Exe 4: Areas list
DONE. Areas = new() on the class; the service treats an empty list as "no filter".
RUN: GET /restaurants?areas=Bole&areas=Piassa  ->  total: ____ (expected 7: 5 Bole + 2 Piassa)
RUN: GET /restaurants  ->  total: ____ (expected 12)

Exe 5: Ambiguous routes
Code is ready in Controllers/AmbiguityLabController.cs (BROKEN, FIX 1 and FIX 2 blocks).
RUN: enable BROKEN, call GET /api/v1/lab/ambiguous/5 and paste the exception below.
Note: the reading sheet says this fails at startup. In my experience attribute routes with identical-looking templates usually start fine and throw AmbiguousMatchException on the first matching request. Record what you actually see.

  <paste exception here>

Fix 1 (constraint): {id:int} + {slug}.   Result: ____
Fix 2 (distinct path): {id:int} + by-slug/{slug}.   Result: ____

Exe 6: ActionResult<RestaurantDto>
DONE in code (GetOne). RUN: screenshot the Swagger schema for GET /restaurants/{id} before (IActionResult) and after (ActionResult<RestaurantDto>).
Before: ____   After: ____

Exe 7: OrdersController
DONE. GET /orders/{id:int} and POST /orders returning CreatedAtAction(nameof(GetOne), ...).
RUN: POST an order and confirm the header reads  Location: http://localhost:5190/api/v1/orders/91
Observed: ____

Exe 8: JSON options
DONE in Program.cs: camelCase, WhenWritingNull, JsonStringEnumConverter.
RUN: record one response body before and after (for example GET /orders/91, status as 0 versus "Placed").
Before: ____   After: ____