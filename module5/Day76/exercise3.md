# Exercise 3: Break it on purpose

## 1. Trailing comma
```json
{"customerPhone":"+251911234567","area":"Bole","items":[{"sku":"doro-wat","qty":2}],}
```
- Expected: syntax error
- Actual: trailing comma not supported (byte position 84)
- Where I was wrong: nothing

## 2. Single quotes
```
{'customerPhone':'+251911234567',"area":"Bole","items":[{"sku":"doro-wat","qty":2}]}
```
- Expected: syntax error
- Actual: ' is an invalid start of a property name (byte position 1)
- Where I was wrong: nothing

## 3. Money as a float
```json
{"customerPhone":"+251911234567","area":"Bole","items":[{"sku":"doro-wat","qty":2,"unitSantim":320.5}]}
```
- Expected: rejected
- Actual: PASS
- Where I was wrong: the schema does not define unitSantim or close the item object, so any value gets through.

## 4. qty out of range
```json
{"customerPhone":"+251911234567","area":"Bole","items":[{"sku":"doro-wat","qty":11}]}
```
- Expected: maximum error
- Actual: NumberTooBig at #/items[0].qty
- Where I was wrong: only the name of the error in .NET

## 5. Unexpected property
```json
{"customerPhone":"+251911234567","area":"Bole","items":[{"sku":"doro-wat","qty":2}],"role":"admin"}
```
- Expected: additionalProperties error
- Actual: NoAdditionalPropertiesAllowed at #/role
- Where I was wrong: only the name of the error in .NET