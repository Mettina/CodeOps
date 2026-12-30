Exercise 2: Extend the order schema

A) Added inside the top-level "properties" of the order schema:

"deliveryWindow": {
  "type": "object",
  "additionalProperties": false,
  "required": ["startsAt", "endsAt"],
  "properties": {
    "startsAt": { "type": "string", "format": "date-time", "pattern": "Z$" },
    "endsAt":   { "type": "string", "format": "date-time", "pattern": "Z$" }
  }
},
"instructions": { "type": "string", "maxLength": 140 }

B) Payload that passes:

{
  "orderId": "A1",
  "items": [{ "sku": "kitfo", "qty": 2, "priceSantim": 41000 }],
  "deliveryWindow": {
    "startsAt": "2026-12-30T09:00:00Z",
    "endsAt": "2026-12-30T10:00:00Z"
  },
  "instructions": "Call at the gate"
}

C) Payload that fails:

{
  "orderId": "A2",
  "items": [{ "sku": "kitfo", "qty": 2, "priceSantim": 41000 }],
  "deliveryWindow": {
    "startsAt": "2026-12-30T09:00:00Z"
  }
}

Rejected by: "required", because endsAt is missing from deliveryWindow.