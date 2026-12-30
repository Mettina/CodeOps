using System.Text.Json;
using NJsonSchema;
using NJsonSchema.Validation;

var schema = await JsonSchema.FromJsonAsync("""
{
  "type": "object",
  "additionalProperties": false,
  "required": ["orderId", "items"],
  "properties": {
    "orderId": { "type": "string", "minLength": 1 },
    "items": {
      "type": "array",
      "minItems": 1,
      "items": {
        "type": "object",
        "additionalProperties": false,
        "required": ["sku", "qty", "priceSantim"],
        "properties": {
          "sku": { "type": "string" },
          "qty": { "type": "integer", "minimum": 1, "maximum": 20 },
          "priceSantim": { "type": "integer", "minimum": 0 }
        }
      }
    },
    "deliveryWindow": {
      "type": "object",
      "additionalProperties": false,
      "required": ["startsAt", "endsAt"],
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
    ["1 trailing comma"] = """{"orderId":"B1","items":[{"sku":"kitfo","qty":2,"priceSantim":41000}],}""",
    ["2 single quotes"] = """{'orderId':'B2',"items":[{"sku":"kitfo","qty":2,"priceSantim":41000}]}""",
    ["3 float money"] = """{"orderId":"B3","items":[{"sku":"kitfo","qty":1,"priceSantim":410.5}]}""",
    ["4 qty range"] = """{"orderId":"B4","items":[{"sku":"kitfo","qty":21,"priceSantim":41000}]}""",
    ["5 extra property"] = """{"orderId":"B5","items":[{"sku":"kitfo","qty":2,"priceSantim":41000}],"tip":500}"""
};

IEnumerable<ValidationError> Flatten(ValidationError e) =>
    e is ChildSchemaValidationError child
        ? child.Errors.Values.SelectMany(x => x).SelectMany(Flatten)
        : new[] { e };

foreach (var (name, json) in payloads)
{
    try
    {
        using var doc = JsonDocument.Parse(json); // strict syntax check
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