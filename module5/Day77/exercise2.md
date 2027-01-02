# Exercise 2: Delivery-tracking table

Assumptions: the key is (order_id, event_at), the area is the order's delivery area, and the courier can change between events.

Violations:
- 1NF: none, if every cell holds one value.
- 2NF: area_code and area_name depend on order_id alone, which is only part of the key.
- 3NF: courier_name depends on courier_phone, not directly on the key.
- 3NF: area_name depends on area_code.

Relations in 3NF:
couriers(id PK, name, phone UNIQUE)
areas(area_code PK, area_name UNIQUE)
orders(id PK, area_code FK -> areas)
delivery_events(order_id FK -> orders, event_at, courier_id FK -> couriers, status,
                PK(order_id, event_at))