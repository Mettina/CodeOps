# Exercise 5: One denormalization

Duplicated value: orders.total_santim
Read path: the order history list, which shows totals without reading every order line.
Authoritative copy: order_items (qty x unit_santim) plus orders.delivery_fee_santim.
How it stays correct: the application writes the order, its lines and the total in one
transaction. Lines are not edited after the order is placed.