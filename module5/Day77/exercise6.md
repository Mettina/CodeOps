# Exercise 6: Isolation levels

1. Courier marks an order delivered: Read committed.
   Update only if the status is still "out for delivery", so it cannot be applied twice.
2. Dashboard summing yesterday's totals: Repeatable read.
   All its queries see the same snapshot.
3. Last portion of doro wat: Serializable.
   Two customers must not both get it. Retry the transaction if it fails.
4. Customer viewing order history: Read committed.
   It only reads, and slightly newer data on the next refresh is fine.