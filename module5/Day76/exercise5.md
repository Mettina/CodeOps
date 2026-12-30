Exercise 5: Translate a payment advice

{
  "reference": "CBE-2026-0314-88214",
  "valueDate": "2026-03-14",
  "amountSantim": 125500,
  "currency": "ETB",
  "debtor": {
    "name": "Almaz Bekele",
    "account": "1000234567890"
  },
  "orderId": "ord_4192",
  "status": "settled",
  "narrative": "Addis Eats order & delivery"
}

What happens to:
Currency attribute: it becomes its own "currency" field, "ETB", and travels with the amount.
Value date: it stays "2026-03-14". It is a calendar date with no time, so adding one would invent information. Midnight in Addis Ababa would become 2026-03-13 in UTC.
1255.00: it becomes the integer 125500 in santim, converted without using a float.

The six canonical forms:
1. Money: 125500, integer santim.
2. Currency: "ETB", ISO 4217.
3. Timestamp: the advice has none, only a date.
4. Local time: nothing to convert.
5. Phone: the advice has none.
6. Identifier: the reference, account and order ID are all strings.

Other changes: &amp; becomes &, the status attribute becomes a field, and the XML namespaces are dropped.