using System.Text.Json;
using NJsonSchema;
using NJsonSchema.Validation;

var schema = await JsonSchema.FromJsonAsync("""
{
  "type": "object",
  "required": ["customerPhone", "area", "items"],
  "additionalProperties": false,
  "properties": {
    "customerPhone": { "type": "string", "pattern": "^(?:\\+251|0)9\\d{8}$" },
    "area": { "type": "string", "enum": ["Bole", "Kazanchis", "Piassa", "Megenagna"] },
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
""");

var payloads = new Dictionary<string, string>
{
    ["1 trailing comma"] = """{"customerPhone":"+251911234567","area":"Bole","items":[{"sku":"doro-wat","qty":2}],}""",
    ["2 single quotes"] = """{'customerPhone':'+251911234567',"area":"Bole","items":[{"sku":"doro-wat","qty":2}]}""",
    ["3 float money"] = """{"customerPhone":"+251911234567","area":"Bole","items":[{"sku":"doro-wat","qty":2,"unitSantim":320.5}]}""",
    ["4 qty range"] = """{"customerPhone":"+251911234567","area":"Bole","items":[{"sku":"doro-wat","qty":11}]}""",
    ["5 extra property"] = """{"customerPhone":"+251911234567","area":"Bole","items":[{"sku":"doro-wat","qty":2}],"role":"admin"}"""
};

IEnumerable<ValidationError> Flatten(ValidationError e) =>
    e is ChildSchemaValidationError child
        ? child.Errors.Values.SelectMany(x => x).SelectMany(Flatten)
        : new[] { e };

foreach (var (name, json) in payloads)
{
    try
    {
        using var doc = JsonDocument.Parse(json);
        var errors = schema.Validate(json);
        Console.WriteLine($"{name}: " + (errors.Count == 0
            ? "PASS"
            : string.Join("; ", errors.SelectMany(Flatten).Select(e => $"{e.Kind} at {e.Path}"))));
    }
    catch (JsonException ex)
    {
        Console.WriteLine($"{name}: {ex.Message}");
    }
}