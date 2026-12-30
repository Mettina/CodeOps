Exercise 3: Break it on purpose

1. Trailing comma
Payload: {"orderId":"B1","items":[{"sku":"kitfo","qty":2,"priceSantim":41000}],}
Expected: syntax error from the parser
Actual: The JSON object contains a trailing comma at the end which is not supported in this mode. LineNumber: 0 | BytePositionInLine: 70.
Where I was wrong: Nothing. The parser rejected it before the schema check.

2. Single quotes
Payload: {'orderId':'B2',"items":[{"sku":"kitfo","qty":2,"priceSantim":41000}]}
Expected: syntax error from the parser
Actual: ''' is an invalid start of a property name. Expected a '"'. LineNumber: 0 | BytePositionInLine: 1.
Where I was wrong: Nothing. The parser stopped at the first single quote.

3. Money as a float
Payload: {"orderId":"B3","items":[{"sku":"kitfo","qty":1,"priceSantim":410.5}]}
Expected: "type" error, must be integer
Actual: IntegerExpected at #/items[0].priceSantim
Where I was wrong: The rule was right, but the .NET name is IntegerExpected. At first I only saw ArrayItemNotValid.

4. qty out of range
Payload: {"orderId":"B4","items":[{"sku":"kitfo","qty":21,"priceSantim":41000}]}
Expected: "maximum" error, must be <= 20
Actual: NumberTooBig at #/items[0].qty
Where I was wrong: The rule was right, but the .NET name is NumberTooBig.

5. Unexpected property
Payload: {"orderId":"B5","items":[{"sku":"kitfo","qty":2,"priceSantim":41000}],"tip":500}
Expected: "additionalProperties" error
Actual: NoAdditionalPropertiesAllowed at #/tip
Where I was wrong: The rule was right, and the error also named the property, tip.