# Exercise 4: ER diagram

```mermaid
erDiagram
    customers ||--o{ orders : places
    restaurants ||--o{ orders : receives
    restaurants ||--o{ menu_items : offers
    orders ||--|{ order_items : contains
    menu_items ||--o{ order_items : "appears in"
    orders ||--o| payments : "paid by"
    orders ||--o{ order_couriers : has
    couriers ||--o{ order_couriers : takes
```

- A customer places zero or more orders. An order is placed by exactly one customer.
- A restaurant receives zero or more orders. An order goes to exactly one restaurant.
- A restaurant offers zero or more menu items. A menu item belongs to exactly one restaurant.
- An order contains one or more order items. An order item belongs to exactly one order.
- A menu item appears in zero or more order items. An order item refers to exactly one menu item.
- An order has zero or one payment. A payment is for exactly one order.
- An order has zero or more courier assignments. An assignment is for exactly one order.
- A courier takes zero or more assignments. An assignment has exactly one courier.