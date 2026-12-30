# Exercise 2: Extend the order schema

## Schema

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "title": "CreateOrderRequest",
  "type": "object",
  "required": ["customerPhone", "area", "items"],
  "additionalProperties": false,
  "properties": {
    "customerPhone": { "type": "string", "pattern": "^(?:\\+251|0)9\\d{8}$" },
    "area": { "type": "string",
              "enum": ["Bole", "Kazanchis", "Piassa", "Megenagna"] },
    "note": { "type": ["string", "null"], "maxLength": 200 },
    "items": {
      "type": "array", "minItems": 1, "maxItems": 20,
      "items": {
        "type": "object",
        "required": ["sku", "qty"],
        "properties": {
          "sku": { "type": "string", "minLength": 2 },
          "qty": { "type": "integer", "minimum": 1, "maximum": 10 }
        }
      }
    },
    "deliveryWindow": {
      "type": "object",
      "required": ["startsAt", "endsAt"],
      "additionalProperties": false,
      "properties": {
        "startsAt": { "type": "string", "format": "date-time", "pattern": "Z$" },
        "endsAt": { "type": "string", "format": "date-time", "pattern": "Z$" }
      }
    },
    "instructions": { "type": "string", "maxLength": 140 }
  }
}
```

## Passes

```json
{
  "customerPhone": "+251911234567",
  "area": "Bole",
  "items": [{ "sku": "doro-wat", "qty": 2 }],
  "deliveryWindow": {
    "startsAt": "2026-12-30T09:00:00Z",
    "endsAt": "2026-12-30T10:00:00Z"
  },
  "instructions": "Call at the gate"
}
```

## Fails

```json
{
  "customerPhone": "+251911234567",
  "area": "Bole",
  "items": [{ "sku": "doro-wat", "qty": 2 }],
  "deliveryWindow": { "startsAt": "2026-12-30T09:00:00Z" }
}
```

Rejected by: `required`, because `endsAt` is missing.