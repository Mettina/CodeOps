# Exercise 3: Many-to-many relationships

## Orders and couriers
order_couriers(order_id FK, courier_id FK, assigned_at, unassigned_at NULL, reason NULL,
               PK(order_id, courier_id, assigned_at))
assigned_at, unassigned_at and reason belong to the assignment itself.
assigned_at is in the key so a courier can be given the same order again.

## Restaurants and promotions
restaurant_promotions(restaurant_id FK, promotion_id FK, starts_at, ends_at,
                      PK(restaurant_id, promotion_id, starts_at))
The dates belong to the pairing because each restaurant can run a promotion at a different time.