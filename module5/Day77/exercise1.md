# Exercise 1: Name the keys

## 1. customers
Candidate keys: id, phone
Primary key: id
Why: A phone number can change or be reassigned, so it stays UNIQUE instead.

## 2. restaurants
Candidate keys: id, licence_no
Primary key: id
Why: A licence can be reissued, so this surrogate key is safer than the natural key licence_no, which stays UNIQUE.

## 3. menu_items
Candidate keys: id, (restaurant_id, sku)
Primary key: id
Why: A single stable id is easier to reference, and (restaurant_id, sku) stays UNIQUE.

## 4. orders
Candidate keys: id
Primary key: id
Why: No business value is sure to be unique, because a customer can place identical orders.

## 5. order_items
Candidate keys: (order_id, menu_item_id)
Primary key: (order_id, menu_item_id)
Why: A line only has meaning inside its order, and each dish appears once with a quantity.

## 6. payments
Candidate keys: id, order_id, (provider, transaction_ref)
Primary key: id
Why: Provider references come from outside systems, so they stay UNIQUE and are not used as the key.