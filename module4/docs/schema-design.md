# Addis Eats schema design

## ER diagram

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

## Relations (3NF)

All `id` columns are bigint identity. Columns are NOT NULL unless marked NULL.
Areas means: CHECK IN ('Bole','Kazanchis','Piassa','Megenagna').
Phone means: CHECK matches ^\+251[79][0-9]{8}$.
Money columns are integer santim. Each table with money has currency CHECK (currency = 'ETB').
Times are timestamptz (stored in UTC). The API shows ids as strings, for example "ord_91".

customers(id PK, name, phone UNIQUE, area)
- phone: Phone. area: Areas.

restaurants(id PK, name, phone, licence_no UNIQUE, area, delivery_fee_santim, currency,
            commission_bps, is_active, opens_at, closes_at)
- phone: Phone. area: Areas. delivery_fee_santim >= 0. commission_bps BETWEEN 0 AND 10000.
- opens_at and closes_at are Addis Ababa local times.

menu_items(id PK, restaurant_id FK, sku, name, category, price_santim, currency)
- UNIQUE (restaurant_id, sku). price_santim > 0.

orders(id PK, customer_id FK, restaurant_id FK, area, contact_phone, status, placed_at,
       scheduled_for NULL, delivery_fee_santim, total_santim, currency)
- area: Areas. contact_phone: Phone.
- status IN ('Placed','Preparing','OutForDelivery','Delivered','Cancelled').
- delivery_fee_santim >= 0. total_santim >= delivery_fee_santim.

order_items(order_id FK, menu_item_id FK, item_name, qty, unit_santim, currency,
            PK(order_id, menu_item_id))
- qty BETWEEN 1 AND 50. unit_santim > 0.

payments(id PK, order_id FK UNIQUE, provider, transaction_ref, amount_santim, currency, paid_at)
- provider IN ('TeleBirr','CbeBirr'). amount_santim > 0.
- UNIQUE (provider, transaction_ref). transaction_ref is text.

couriers(id PK, name, phone UNIQUE)
- phone: Phone.

order_couriers(order_id FK, courier_id FK, assigned_at, unassigned_at NULL,
               PK(order_id, courier_id, assigned_at))
- unassigned_at >= assigned_at.
- Only one row per order may have unassigned_at NULL.

## Delete rules

| Foreign key | Rule | Reason |
|---|---|---|
| menu_items -> restaurants | RESTRICT | Deactivate a restaurant instead of losing its menu |
| orders -> customers | RESTRICT | Keep the financial record; anonymise the person |
| orders -> restaurants | RESTRICT | Order history must stay |
| order_items -> orders | CASCADE | A line has no meaning without its order |
| order_items -> menu_items | RESTRICT | A dish that was sold cannot be removed |
| payments -> orders | RESTRICT | Never lose a payment record |
| order_couriers -> orders | CASCADE | An assignment belongs to its order |
| order_couriers -> couriers | RESTRICT | Keep delivery history |

## Design note: deliberate exceptions

| Copied value | Authoritative copy | What keeps it correct |
|---|---|---|
| order_items.item_name, unit_santim | Itself, at time of order (menu_items is today's value) | Written once, never updated |
| orders.delivery_fee_santim | Itself, at time of order | Written once, never updated |
| orders.total_santim | order_items plus delivery_fee_santim | Written in the same transaction; lines are not edited |

Login accounts and complaints are left out of this version.