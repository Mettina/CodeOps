Exercise 1: Classify ten datasets

1. Order totals
Type: Structured
Store: Relational
Why: They are fixed numeric columns that must add up.

2. Dish photograph
Type: Unstructured
Store: Object storage
Why: Image bytes have no fields to query.

3. Courier GPS trail
Type: Semi-structured
Store: Document
Why: It is a variable-length list of points.

4. Restaurant opening hours
Type: Semi-structured
Store: Document
Why: Split shifts and holidays make the nesting vary.

5. Support-call recording
Type: Unstructured
Store: Object storage
Why: Audio has no fields until transcribed.

6. TeleBirr settlement report
Type: Structured
Store: Relational
Why: Assuming it is a table, every row has the same columns.

7. Customer addresses
Type: Semi-structured
Store: Document
Why: Landmarks and address parts differ between customers.

8. Scanned CBE slip
Type: Unstructured
Store: Object storage
Why: It is a picture of text, not data fields.

9. Delivery status events
Type: Semi-structured
Store: Document
Why: Each status can carry different details.

10. Menu prices
Type: Structured
Store: Relational
Why: Each item has one typed price.