Day 57: REST API Design

Where each exercise lives. Everything written is in README.md under "API design (Day 57)".

Exe 1: Route table with every failure code
README: "Route table". Done.
Commit: day57 ex1 route table with failure codes

Exe 2: Identifier or filter
README: "Identifier or filter". Nothing needed to move; every identifier was already in the path and every filter in the query.
Commit: day57 ex2 identifier vs filter audit

Exe 3: Verbs in paths
README: "Verbs in paths". No path has a verb; the two closest lab routes are rewritten three ways each, with a choice and a reason.
Commit: day57 ex3 verb audit

Exe 4: Error catalogue (at least eight codes)
README: "Error catalogue" has nine. Six are implemented in code (Errors/ErrorCodes.cs), three are planned for Day 58.
Commit: day57 ex4 error catalogue and one ProblemDetails shape

Exe 5: Four status codes
README: "Status code decisions". Done.
Commit: day57 ex5 status code decisions

Exe 6: Rewrite the twelve routes from the class handout
NOT DONE. Needs the handout. For each original route write the rewritten route and the rule it broke
(plural, noun not verb, lowercase and hyphenated, no extension, no trailing slash, identifier in path, filter in query).
Commit: day57 ex6 rewrite handout routes

Exe 7: REST, GraphQL or gRPC
README: "REST, GraphQL or gRPC". Done.
Commit: day57 ex7 technology comparison

Exe 8: Unknown query parameters
README: "Design choices". Decision: ignore. Implemented by default and shown in AddisEats.Api.http (?aera=Bole returns all restaurants).
Commit: day57 ex8 unknown query parameters ignored

Run and record (could not run .NET here)
1. GET /restaurants?limit=100000  ->  status ____  code ____   (expected 400, VALIDATION_FAILED)
2. GET /restaurants/9999          ->  status ____  code ____   (expected 404, RESTAURANT_NOT_FOUND)
3. POST /menu with priceEtb 0     ->  status ____  code ____   (expected 422, AMOUNT_INVALID)
4. GET /restaurants?aera=Bole     ->  total ____               (expected 12, parameter ignored)
