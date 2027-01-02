## Data contract

All request and response bodies are UTF-8 JSON.

### Canonical forms

| Concept | Form | Example |
|---|---|---|
| Money | integer santim | 96000 |
| Currency | ISO 4217 code, sent with every amount | "ETB" |
| Timestamp | ISO-8601 UTC, Z suffix | "2027-01-15T09:30:00Z" |
| Local time | Africa/Addis_Ababa (UTC+03:00), display only | 12:30 |
| Phone | +251 followed by 9 digits | "+251911234567" |
| Identifier | integer, as my API does now (course standard: string) | 91 |

### Create order

Request schema: [order.schema.json](../order.schema.json)
Examples: [fixtures](../fixtures)

### Validation error (422)

```json
{
  "code": "VALIDATION_FAILED",
  "message": "The order could not be accepted.",
  "fieldErrors": [
    { "pointer": "/items/0/qty", "rule": "maximum", "message": "Quantity must be between 1 and 50." }
  ]
}
```

### One menu item, three ways

JSON:
```json
{ "id": 1, "name": "Doro Wat", "category": "Main", "priceSantim": 45000, "currency": "ETB" }
```

XML:
```xml
<menuItem id="1">
  <name>Doro Wat</name>
  <category>Main</category>
  <price currency="ETB">45000</price>
</menuItem>
```

CSV:
```csv
id,name,category,price_santim,currency
1,Doro Wat,Main,45000,ETB
```

### Where the current API differs

- Money is decimal ETB, not santim, and no currency is returned.
- Validation errors return 400, not 422 with "fieldErrors".
- Phone numbers are not converted to the +251 form.
- The area is any text of 2 to 60 characters, not a fixed list.
- Unknown fields are ignored, not rejected.
- scheduledFor does not require the Z suffix.