# Test cases: Personal budget summary

The personal budget summary shows one member their own budget for a trip, what they have spent
(their share of the trip's expenses) and the planned cost of the activities they voted for.

## Scope

| Layer | Unit under test | File |
|---|---|---|
| Java gRPC server | `BudgetServiceImpl.getPersonalBudgetSummary` | `Java/TagalongJavaServer/src/main/java/tagalong/server/BudgetServiceImpl.java` |
| Java gRPC server | `TripAccess.checkMember` | `Java/TagalongJavaServer/src/main/java/tagalong/server/TripAccess.java` |
| Java gRPC server | `BudgetDAOImpl.getBudgetSummary` | `Java/TagalongJavaServer/src/main/java/tagalong/dao/BudgetDAOImpl.java` |
| C# WebApi | `BudgetController.GetBudgetSummary` | `C#/WebApi/Controllers/BudgetController.cs` |
| C# WebApi | `BudgetService.GetBudgetSummaryAsync` | `C#/WebApi/Services/BudgetService.cs` |
| C# WebApi | `BudgetSummaryDto.Planned` | `C#/Tagalong.Contracts/DTOs/BudgetSummaryDto.cs` |
| C# WebApi | `RpcExceptionHandler` / `GrpcStatusExtensions.ToHttpStatus` (error mapping) | `C#/WebApi/Infrastructure/RpcExceptionHandler.cs`, `C#/WebApi/Extensions/GrpcStatusExtensions.cs` |

### Requirements the tests are built from

- R1: A member can get their own budget summary for a trip: `GET /api/trips/{tripId}/budget`.
- R2: The budget is personal. It is the caller's own `trip_members.budget`, and the caller comes from the JWT.
- R3: When no budget is set, `budget` is `null`. A budget of `0` is a set budget and is returned as `0`.
- R4: The activities listed are only the activities on that trip that the caller **upvoted** (`votes.value = 1`). Downvotes, activities nobody voted for, activities other members upvoted and activities on other trips are not counted.
- R5: Each activity is listed with its title and its price per person. An activity without a price counts as 0.
- R6: `planned` is the sum of the listed activities' prices.
- R7: Errors: no or invalid token → 401; trip id 0 or negative → 422; trip does not exist → 404; caller is not a member → 403; database error → 500; Java server unreachable → 503.
- R8: `spent` is the caller's share of every expense on the trip that they are part of, whoever paid it. Expenses they are not part of and expenses on other trips are not counted. With no expenses, `spent` is `0`.

---

## 1. Black-box test cases

Black-box tests are designed from the requirements only, using equivalence partitioning and
boundary value analysis. They are run against the public API (`GET /api/trips/{tripId}/budget`)
with the whole stack running (PostgreSQL, Java server, WebApi). They can be run from
`C#/WebApi/WebApi.http` or `WebApi-rider.http`.

### 1.1 Equivalence classes

| Input / state | Valid classes | Invalid classes |
|---|---|---|
| Token | V1: valid JWT for an existing user | I1: no token; I2: expired or tampered token |
| `tripId` | V2: positive id of a trip the caller is a member of | I3: `0`; I4: negative; I5: positive id of a trip that does not exist; I6: existing trip the caller is not a member of; I7: not a number or larger than `long` |
| Caller's budget | V3: not set (NULL); V4: `0`; V5: positive | (negative is blocked by the database `CHECK (budget >= 0)` and by `PUT`) |
| Activities on the trip | V6: none; V7: some, caller voted on none; V8: caller upvoted some; V9: caller downvoted some; V10: another member upvoted, caller did not; V11: caller upvoted an activity on another trip | |
| Activity price | V12: positive; V13: `0`; V14: NULL; V15: decimals | |
| Expenses on the trip | V16: none; V17: a personal payment (caller paid, only the caller shares it); V18: caller paid, shared with others; V19: someone else paid, caller is part of it; V20: caller is not part of it; V21: an expense on another trip | |

### 1.2 Boundary values

| Variable | Boundaries tested |
|---|---|
| `tripId` | `-1`, `0` (invalid), `1` (lowest valid), `9223372036854775807` (largest `long`, trip does not exist), `9223372036854775808` (does not fit in `long`) |
| Budget | not set, `0`, `0.01`, `9999999999.99` (largest `NUMERIC(12,2)`) |
| Number of upvoted activities | `0`, `1`, more than 1 |
| Activity price | NULL, `0`, `0.01` |
| Number of expenses the caller is part of | `0`, `1`, more than 1 |
| Caller's share of an expense | a share that does not split evenly (`100` between 3: `33.33` / `33.33` / `33.34`) |

### 1.3 Test data

Seed before running (all three users are members of trip A unless the case says otherwise):

| Name | Data |
|---|---|
| User A | the caller, logged in, gets token `tokenA` |
| User B | another member of trip A |
| User C | a user who is not a member of trip A |
| Trip A | the trip under test, id = `{tripA}` |
| Trip X | another trip where user A is a member |
| Act 1 | trip A, "Museum", price 100.00 |
| Act 2 | trip A, "Dinner", price 250.50 |
| Act 3 | trip A, "Boat tour", price NULL |
| Act 4 | trip A, "Picnic", price 0.00 |
| Act 5 | trip X, "Zoo", price 75.00 |
| Exp 1 | trip A, "Souvenir", 40.00, paid by A, split between A only (personal payment) |
| Exp 2 | trip A, "Airbnb", 900.00, paid by A, split between A and B (450.00 each) |
| Exp 3 | trip A, "Dinner", 300.00, paid by B, split between A and B (150.00 each) |
| Exp 4 | trip A, "Beer", 60.00, paid by B, split between B only (A is not part of it) |
| Exp 5 | trip X, "Taxi", 80.00, paid by A, split between A only |

Expenses are added with `POST /api/trips/{tripId}/expenses`, and only in the cases that name them.

### 1.4 Test cases

All requests are `GET /api/trips/{tripId}/budget` with header `Authorization: Bearer <token>`
unless stated otherwise. Response shape: `{ "budget": number|null, "activities": [{ "title", "price" }], "spent": number, "planned": number }`.

| ID | Classes | Precondition | Input | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| BB-01 | V1 V2 V3 V6 | A has no budget on trip A. No activities on trip A. | `tripId={tripA}`, `tokenA` | 200. `budget: null`, `activities: []`, `planned: 0` | | |
| BB-02 | V1 V2 V4 V6 | A's budget on trip A is `0`. No activities. | `tripId={tripA}`, `tokenA` | 200. `budget: 0` (not `null`), `activities: []`, `planned: 0` | | |
| BB-03 | V1 V2 V5 V6 | A's budget is `0.01`. | `tripId={tripA}`, `tokenA` | 200. `budget: 0.01` | | |
| BB-04 | V5 | A's budget is `9999999999.99`. | `tripId={tripA}`, `tokenA` | 200. `budget: 9999999999.99` | | |
| BB-05 | V5 V7 | A's budget is `3000`. Act 1 and Act 2 exist; A has not voted. | `tripId={tripA}`, `tokenA` | 200. `budget: 3000`, `activities: []`, `planned: 0` | | |
| BB-06 | V5 V8 V12 | Budget `3000`. A upvoted Act 1. | `tripId={tripA}`, `tokenA` | 200. `activities: [{Museum, 100}]`, `planned: 100` | | |
| BB-07 | V8 V12 V15 | Budget `3000`. A upvoted Act 1 and Act 2. | `tripId={tripA}`, `tokenA` | 200. Both activities listed (any order), `planned: 350.5` | | |
| BB-08 | V9 | A upvoted Act 1 and **downvoted** Act 2. | `tripId={tripA}`, `tokenA` | 200. Only Museum listed, `planned: 100` | | |
| BB-09 | V10 | B upvoted Act 2. A upvoted only Act 1. | `tripId={tripA}`, `tokenA` | 200. Only Museum listed. Dinner is not counted for A. | | |
| BB-10 | V3 V8 | A has **no** budget but upvoted Act 1. | `tripId={tripA}`, `tokenA` | 200. `budget: null`, Museum listed, `planned: 100` (activities are returned even without a budget) | | |
| BB-11 | V4 V8 | A's budget is `0`. A upvoted Act 1. | `tripId={tripA}`, `tokenA` | 200. `budget: 0`, `planned: 100` (over budget) | | |
| BB-12 | V14 | A upvoted Act 3 (price NULL). | `tripId={tripA}`, `tokenA` | 200. `[{Boat tour, 0}]`, `planned: 0` | | |
| BB-13 | V13 | A upvoted Act 4 (price 0). | `tripId={tripA}`, `tokenA` | 200. `[{Picnic, 0}]`, `planned: 0` | | |
| BB-14 | V11 | A upvoted Act 5 on trip X and nothing on trip A. | `tripId={tripA}`, `tokenA` | 200. `activities: []`. Act 5 appears only on `GET /api/trips/{tripX}/budget`. | | |
| BB-15 | R2 | A's budget is `3000`, B's budget is `500`. | `tripId={tripA}`, token for **B** | 200. `budget: 500` (B's own, not A's) | | |
| BB-16 | V2 boundary | Trip with id `1` exists and A is a member. | `tripId=1`, `tokenA` | 200 | | |
| BB-17 | I3 | – | `tripId=0`, `tokenA` | 422. Detail "en rejse skal bruges for at kunne finde data" | | |
| BB-18 | I4 | – | `tripId=-1`, `tokenA` | 422 | | |
| BB-19 | I5 | No trip with that id. | `tripId=9223372036854775807`, `tokenA` | 404. Detail "Rejsen findes ikke" | | |
| BB-20 | I6 | C is not a member of trip A. | `tripId={tripA}`, token for **C** | 403. Detail "Du er ikke medlem af denne rejse" | | |
| BB-21 | I7 | – | `tripId=abc` | 404 (the route `{tripId:long}` does not match) | | |
| BB-22 | I7 boundary | – | `tripId=9223372036854775808` | 404 (does not fit in `long`, route does not match) | | |
| BB-23 | I1 | – | `tripId={tripA}`, no `Authorization` header | 401 | | |
| BB-24 | I2 | – | `tripId={tripA}`, expired or altered token | 401 | | |
| BB-25 | R7 | Java server stopped. | `tripId={tripA}`, `tokenA` | 503, no internal details in the body | | |
| BB-26 | R7 | Java server running, PostgreSQL stopped. | `tripId={tripA}`, `tokenA` | 500, no internal details in the body | | |
| BB-27 | R4 | A upvoted Act 1, then changed the vote to a downvote. | `tripId={tripA}`, `tokenA` | 200. Museum no longer listed | | |
| BB-28 | R6 | A upvoted two activities priced `100.10` and `200.20`. | `tripId={tripA}`, `tokenA` | 200. `planned` is 300.30. See note 1. | | |
| BB-29 | V16 | No expenses on trip A | `tripId={tripA}`, `tokenA` | 200. `spent: 0` | | |
| BB-30 | V17 | Exp 1 | `tripId={tripA}`, `tokenA` | 200. `spent: 40` | | |
| BB-31 | V18 | Exp 2 | `tripId={tripA}`, `tokenA` | 200. `spent: 450` (A's share, not the 900 A paid) | | |
| BB-32 | V19 | Exp 3 | `tripId={tripA}`, `tokenA` | 200. `spent: 150` (counted although B paid) | | |
| BB-33 | V20 | Exp 4 | `tripId={tripA}`, `tokenA` | 200. `spent: 0` | | |
| BB-34 | V21 | Exp 5 | `tripId={tripA}`, `tokenA` | 200. `spent: 0`. On `GET /api/trips/{tripX}/budget`: `spent: 80`. | | |
| BB-35 | V17 – V20, many | Exp 1 – Exp 4 | `tripId={tripA}`, `tokenA` | 200. `spent: 640` (40 + 450 + 150) | | |
| BB-36 | R2 R8 | Exp 1 – Exp 4 | `tripId={tripA}`, token for **B** | 200. `spent: 660` (B's shares: 450 + 150 + 60) | | |
| BB-37 | boundary | A third member joins trip A. An expense of `100` paid by A, split between all three. | `tripId={tripA}`, each member's token | The three `spent` values are `33.33`, `33.33` and `33.34` in some order and add up to `100` | | |
| BB-38 | V3 V17 | A has **no** budget, Exp 1 | `tripId={tripA}`, `tokenA` | 200. `budget: null`, `spent: 40` (spent is returned without a budget) | | |
| BB-39 | R8 | Exp 3, then B changes its amount to 500 | `tripId={tripA}`, `tokenA` | 200. `spent: 250` | | |
| BB-40 | R8 | Exp 3, then it is deleted | `tripId={tripA}`, `tokenA` | 200. `spent: 0` | | |

**Note 1 (BB-28):** prices are sent as `double`, so `100.10 + 200.20` comes out as
`300.29999999999995` in the JSON. The page rounds when it formats the number, so the user still
sees 300 kr, but a test that compares exactly with `300.3` fails. Compare with a tolerance, or
change the price and sum to `decimal` if exact amounts matter.

---

## 2. White-box test cases

White-box tests are designed from the code, so that every statement and every branch (each
outcome of every decision) runs at least once. They are unit tests: the database and the gRPC
connection are replaced with stubs, except for the DAO, which runs against a test database.

### 2.1 `BudgetServiceImpl.getPersonalBudgetSummary` (Java)

Control flow:

```
 1  tripId = request.getTripId(); userId = request.getUser()
 D1 if (tripId <= 0)                      ── true ──> onError(INVALID_ARGUMENT); return        [P1]
 D4 if (userId <= 0)                      ── true ──> onError(INVALID_ARGUMENT); return        [P6]
 2  try:
 3      tripAccess.checkMember(tripId, userId)
            └─ throws StatusRuntimeException ──> catch D2 ──> onError(ex)                        [P2]
            └─ throws SQLException           ──> catch D3 ──> onError(INTERNAL "Databasefejl")   [P3]
 4      summary = budgetDao.getBudgetSummary(tripId, userId)
            └─ throws SQLException           ──> catch D3 ──> onError(INTERNAL)                  [P4]
 5      onNext(summary); onCompleted()                                                           [P5]
```

Stubs: a `BudgetDAO` stub that returns a fixed summary or throws `SQLException`, and a `TripDAO`
stub (given to a real `TripAccess`) whose `findById` and `isMember` return set values or throw.
A recording `StreamObserver` captures `onNext`, `onError` and `onCompleted`.

| ID | Path | Input | Stub setup | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| WB-J01 | P1 (D1 true, boundary) | `tripId=0`, `user=1` | – | `onError` with `INVALID_ARGUMENT`. `checkMember` and the DAO are **not** called. No `onNext`, no `onCompleted`. | | |
| WB-J02 | P1 (D1 true) | `tripId=-5`, `user=1` | – | Same as WB-J01 | | |
| WB-J03 | P5 (D1 false, boundary) | `tripId=1`, `user=1` | trip 1 exists, user is member, DAO returns summary S | `onNext(S)` once, then `onCompleted`. No `onError`. | | |
| WB-J04 | P2 (NOT_FOUND) | `tripId=7`, `user=1` | `findById(7)` returns empty | `onError` with `NOT_FOUND`, "Rejsen findes ikke". DAO not called. | | |
| WB-J05 | P2 (PERMISSION_DENIED) | `tripId=7`, `user=2` | trip exists, `isMember` returns false | `onError` with `PERMISSION_DENIED`. DAO not called. | | |
| WB-J06 | P3 | `tripId=7`, `user=1` | `findById` throws `SQLException` | `onError` with `INTERNAL`, "Databasefejl" | | |
| WB-J07 | P4 | `tripId=7`, `user=1` | member OK, DAO throws `SQLException` | `onError` with `INTERNAL`. No `onNext`. | | |
| WB-J08 | P5, arguments | `tripId=7`, `user=3` | member OK | DAO is called with `(7, 3)` in that order (trip, then user) | | |
| WB-J23 | P6 (D4 true, boundary) | `tripId=7`, `user=0` | – | `onError` with `INVALID_ARGUMENT`, "en bruger skal bruges for at kunne finde data". `checkMember` and the DAO are **not** called. | | |
| WB-J24 | P6 (D4 true) | `tripId=7`, `user=-1` | – | Same as WB-J23 | | |
| WB-J25 | P1 before P6 | `tripId=0`, `user=0` | – | `onError` with the **trip** message (the trip id is checked first) | | |

### 2.2 `TripAccess.checkMember` (Java)

```
 D1 if (findById(tripId).isEmpty())  ── true ──> throw NOT_FOUND           [P1]
 D2 if (!isMember(tripId, userId))   ── true ──> throw PERMISSION_DENIED   [P2]
                                     ── false ─> return normally           [P3]
```

| ID | Path | Stub setup | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-J09 | P1 | `findById` empty | Throws `StatusRuntimeException` with `NOT_FOUND`. `isMember` is not called. | | |
| WB-J10 | P2 | `findById` returns a trip, `isMember` false | Throws `PERMISSION_DENIED` | | |
| WB-J11 | P3 | `findById` returns a trip, `isMember` true | Returns without throwing | | |

### 2.3 `BudgetDAOImpl.getBudgetSummary` (Java)

The DAO runs SQL, so these tests run against a test PostgreSQL database built from
`Java/TagalongJavaServer/database/schema.sql` and filled per test. Decisions in the code and in
the queries:

```
 E  SELECT COALESCE(SUM(ep.share), 0) ... WHERE e.trip_id = ? AND ep.user_id = ?
                                                                (always one row: 0 when no shares)
 Q1 LEFT JOIN activities ... AND EXISTS(upvote by this user)   (row per upvoted activity, or one row with NULL title)
 Q2 WHERE tm.trip_id = ? AND tm.user_id = ?                    (0 rows when not a member)
 L  while (resultSet.next())                                    0 / 1 / many iterations
 D1 if (budget != null)                                        true / false
 D2 if (title != null)                                         true / false
```

| ID | Covers | Database setup | Call | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| WB-J12 | L 0 times (Q2 no rows) | user 2 is not a member of trip 1 | `(1, 2)` | Empty summary: `hasTripBudget()` false, no activities | | |
| WB-J13 | L once, D1 false, D2 false | member, budget NULL, no activities | `(1, 1)` | `hasTripBudget()` false, no activities | | |
| WB-J14 | L once, D1 true (value 0), D2 false | member, budget `0`, no activities | `(1, 1)` | `hasTripBudget()` **true**, `getTripBudget()` 0 | | |
| WB-J15 | L once, D1 true, D2 true | budget `500`, one upvoted activity "A" at 120 | `(1, 1)` | budget 500, one activity ("A", 120) | | |
| WB-J16 | L many, D1 true, D2 true | budget `500`, upvoted "A" 120 and "B" 80 | `(1, 1)` | budget 500, two activities, budget set once (not duplicated) | | |
| WB-J17 | L many, D1 false, D2 true | budget NULL, upvoted "A" and "B" | `(1, 1)` | `hasTripBudget()` false, two activities | | |
| WB-J18 | Q1 EXISTS false (downvote) | user 1 downvoted "A" | `(1, 1)` | No activities. One row with NULL title, so D2 false. | | |
| WB-J19 | Q1 EXISTS false (other user) | user 2 upvoted "A", user 1 did not | `(1, 1)` | No activities | | |
| WB-J20 | Q1 join on trip | user 1 upvoted an activity on trip 2 | `(1, 1)` | No activities | | |
| WB-J21 | D2 true, price NULL | upvoted "A" with `price_per_person` NULL | `(1, 1)` | Activity ("A", 0) | | |
| WB-J22 | Parameter order | trip 1 / user 2 and trip 2 / user 1 both exist with different budgets | `(1, 2)` | Budget of trip 1 / user 2 (shows `tripId` and `userId` are bound to the right `?`) | | |
| WB-J26 | E, no shares (COALESCE) | member, no expenses | `(1, 1)` | `getExpenseShare()` 0 | | |
| WB-J27 | E, one share | user 1 has a share of 40.00 | `(1, 1)` | 40 | | |
| WB-J28 | E, many shares, whoever paid | user 1's shares 450.00 (user 1 paid) and 150.00 (user 2 paid) | `(1, 1)` | 600 | | |
| WB-J29 | E, filters | user 2's share on trip 1; user 1's share on trip 2 | `(1, 1)` | 0 | | |
| WB-J30 | E, parameter order | user 2 has shares on trip 1, user 1 on trip 2 | `(1, 2)` | user 2's trip 1 total | | |
| WB-J31 | E and Q2 together | user 2 is not a member of trip 1 and has no shares | `(1, 2)` | budget not set, no activities, `getExpenseShare()` 0 | | |

### 2.4 `BudgetService.GetBudgetSummaryAsync` (C#)

```
 1  grpcResult = await budgetGateway.GetPersonalBudgetSummary(userId, tripId)
 D1 Budget = grpcResult.HasTripBudget ? grpcResult.TripBudget : null
 L  Activities = RegisteredActivityExpenses.Select(MapToActivityExpenseDto)   0 / 1 / many
 3  Spent = grpcResult.ExpenseShare
```

Stub: an `IBudgetGateway` that records its arguments and returns a set `PersonalBudgetSummary`.

| ID | Covers | Gateway returns | Call | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| WB-C01 | D1 false | `TripBudget` not set, no activities, `ExpenseShare` 0 | `(tripId: 5, userId: 9)` | `Budget == null`, `Activities` empty, `Spent == 0` | | |
| WB-C02 | D1 true, value 0 | `TripBudget = 0` | `(5, 9)` | `Budget == 0` (not null) | | |
| WB-C03 | D1 true | `TripBudget = 1500.5` | `(5, 9)` | `Budget == 1500.5` | | |
| WB-C04 | L once | one `ActivityExpense("Museum", 100)` | `(5, 9)` | One `ActivityExpenseDto` with the same title and price | | |
| WB-C05 | L many, order kept | ("A", 1), ("B", 2), ("C", 3) | `(5, 9)` | Three DTOs in the same order with matching values | | |
| WB-C06 | Argument order | anything | `(tripId: 5, userId: 9)` | Gateway called with `userId = 9`, `tripId = 5` | | |
| WB-C19 | `Spent` mapping | `ExpenseShare = 640.5` | `(5, 9)` | `Spent == 640.5` | | |
| WB-C07 | Exception path | gateway throws `RpcException(NotFound)` | `(5, 9)` | The same `RpcException` reaches the caller (not caught in the service) | | |

### 2.5 `BudgetSummaryDto.Planned` (C#)

| ID | Covers | Input `Activities` | Expected `Planned` | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-C08 | empty sequence | `[]` | `0` | | |
| WB-C09 | one item | `[100]` | `100` | | |
| WB-C10 | many items | `[100, 250.5, 0]` | `350.5` | | |
| WB-C11 | double rounding | `[100.1, 200.2]` | `300.3` with tolerance `1e-9` (exact comparison fails, see note 1) | | |

### 2.6 `BudgetController.GetBudgetSummary` and error mapping (C#)

The action has no branches of its own: it reads the user id from the token, calls the service and
returns `Ok`. The branches are in `GetUserId` and in the error mapping.

| ID | Covers | Setup | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-C12 | Success path | `User` has `NameIdentifier = "9"`, service stub returns DTO D | `OkObjectResult` with value D. Service called with `(tripId, 9)`. | | |
| WB-C13 | `GetUserId` invalid claim | `User` has no `NameIdentifier` claim | `InvalidOperationException` (only reachable if `[Authorize]` is removed) | | |
| WB-C14 | Mapping `NotFound` | `StatusCode.NotFound.ToHttpStatus()` | `404` | | |
| WB-C15 | Mapping `PermissionDenied` | `StatusCode.PermissionDenied.ToHttpStatus()` | `403` | | |
| WB-C16 | Mapping `InvalidArgument` | `StatusCode.InvalidArgument.ToHttpStatus()` | `422` | | |
| WB-C17 | Mapping `Unavailable` | `StatusCode.Unavailable.ToHttpStatus()` | `503` | | |
| WB-C18 | Mapping `Internal` | `StatusCode.Internal.ToHttpStatus()` | `null` (falls through to the normal 500 handling) | | |

### 2.7 Coverage summary

| Unit | Decisions / branches | Covered by |
|---|---|---|
| `BudgetServiceImpl` | D1 true/false, D4 true/false, catch `StatusRuntimeException`, catch `SQLException` (from `checkMember` and from the DAO), success | WB-J01 – WB-J08, WB-J23 – WB-J25 |
| `TripAccess.checkMember` | D1 true/false, D2 true/false | WB-J09 – WB-J11 |
| `BudgetDAOImpl` | loop 0/1/many, D1 true/false, D2 true/false, `EXISTS` true/false, join on trip, parameter binding, expense share query (none / one / many / filters) | WB-J12 – WB-J22, WB-J26 – WB-J31 |
| `BudgetService` | D1 true/false, mapping 0/1/many, `Spent`, argument order, exception passed on | WB-C01 – WB-C07, WB-C19 |
| `BudgetSummaryDto.Planned` | empty / one / many, rounding | WB-C08 – WB-C11 |
| `BudgetController` + error mapping | success, missing claim, each status used by this endpoint | WB-C12 – WB-C18 |

All statements and both outcomes of every decision in the listed units are covered (100 %
statement and branch coverage for these units).

## 3. Observations found while writing the cases

- **Rounding (BB-28, WB-C11):** money is `double` from the database to the JSON, so sums can be off in the last digits. `decimal` in C# and `BigDecimal` in Java would keep amounts exact.
- **Spent is summed in the database.** The shares are `NUMERIC(12,2)` and summed in SQL, so the total is exact until it becomes a `double` for gRPC and JSON. The rounding note above applies to it too.
- **`RegisteredExpenses` in `budget.proto` is still never filled.** The Budget page gets the expense list from `GET /api/trips/{tripId}/expenses` instead, so the field could be removed.
- **User id validation:** `BudgetServiceImpl` rejects a user id of 0 or less with `INVALID_ARGUMENT` (WB-J23 – WB-J25). Through the API the user id always comes from a valid token, so this is only reachable by calling the gRPC service directly.
