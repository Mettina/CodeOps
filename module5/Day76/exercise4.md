Exercise 4: Repair three CSV rows
Assumed columns: code,name,price_santim,area

Row 1
Original: Kitfo, "Leb Leb",41000,Bole
Problem: There is a space before the opening quote, so the quotes are read as part of the value.
Fixed: Kitfo,Leb Leb,41000,Bole
Naive split: [Kitfo] [ "Leb Leb"] [41000] [Bole]
The second value keeps its leading space and quotes.

Row 2
Original: shiro,Shiro "no butter",18000,Piassa
Problem: There are quotes inside a field that is not quoted.
Fixed: shiro,"Shiro ""no butter""",18000,Piassa
Naive split: [shiro] [Shiro "no butter"] [18000] [Piassa]
It looks correct by luck. It would break on the fixed line by keeping all the extra quotes.

Row 3
Original: tibs,Tibsspecial,28500,,Bole
Problem: An extra comma makes five fields instead of four. The name also appears to be missing a space.
Fixed: tibs,Tibs special,28500,Bole
Naive split: [tibs] [Tibsspecial] [28500] [] [Bole]
The area is read as empty and Bole falls into a fifth column.
