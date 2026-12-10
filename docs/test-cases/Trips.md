# Test cases: Trips

Create a trip and list your trips.

## Scope

| Layer | Unit under test | File |
|---|---|---|
| C# WebApi | `TripsController` | `C#/WebApi/Controllers/TripsController.cs` |
| C# WebApi | `TripService.Create`, `TripService.GetTripsForUser` | `C#/WebApi/Services/TripService.cs` |
| C# WebApi | `CreateTripRequest.Validate` | `C#/WebApi/Extensions/RequestExtensions.cs` |
| Java gRPC server | `TripServiceImpl.createTrip`, `listTripsForUser`, `getTrip`, `listMembers` | `Java/TagalongJavaServer/src/main/java/tagalong/server/TripServiceImpl.java` |
| Java gRPC server | `TripDAOImpl.create`, `findByUser`, `toTrip` | `Java/TagalongJavaServer/src/main/java/tagalong/dao/TripDAOImpl.java` |

### Requirements

- T1: A logged-in user creates a trip with `POST /api/trips` → 201 with the trip. Only the title is required. Destination, description, start date, end date and budget are optional.
- T2: The end date cannot be before the start date. A trip can start and end on the same day.
- T3: The budget cannot be negative. `0` is allowed.
- T4: The creator becomes a member of the trip.
- T5: `GET /api/trips?inactive=false` lists the caller's trips that have not ended. A trip ending today and a trip without an end date count as not ended. `inactive=true` lists the trips that have ended. Leaving out `inactive` means `false`.
- T6: Trips are sorted by start date. Trips without a start date come last.
- T7: A user only sees trips they are a member of.

---

## 1. Black-box test cases

### 1.1 Equivalence classes

| Input | Valid classes | Invalid classes |
|---|---|---|
| Title | V1: non-empty | I1: empty or spaces |
| Dates | V2: none; V3: only start; V4: only end; V5: end after start; V6: end = start | I2: end before start; I3: not a date |
| Budget | V7: not given; V8: `0`; V9: positive | I4: negative |
| `inactive` filter | V10: `false` / left out; V11: `true` | |
| End date vs today (UTC) | V12: before today (ended); V13: today; V14: after today; V15: none | |

### 1.2 Boundary values

| Variable | Boundaries tested |
|---|---|
| End date vs start date | one day before (invalid), same day (valid), one day after (valid) |
| End date vs today | yesterday (inactive), today (active), tomorrow (active) |
| Budget | `-0.01` (invalid), `0` (valid), `0.01` (valid) |

### 1.3 Test cases

All requests use `tokenA` unless stated.

| ID | Classes | Precondition | Input | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| BB-T01 | V1 V2 V7 | – | `POST /api/trips` `{title: "Berlin"}` | 201. Body has an `id`, title "Berlin", no dates, no budget, and Alice as the only member. | | |
| BB-T02 | V1 V5 V9 | – | `{title: "Rome", destination: "Italy", description: "Food", startDate: "2027-05-01", endDate: "2027-05-07", budget: 3000}` | 201 with every value returned as sent | | |
| BB-T03 | V6 | – | `startDate` = `endDate` = `2027-05-01` | 201 | | |
| BB-T04 | V3 | – | only `startDate` | 201 | | |
| BB-T05 | V4 | – | only `endDate` | 201 | | |
| BB-T06 | I2 boundary | – | `startDate: "2027-05-02", endDate: "2027-05-01"` | 422, error on `EndDate` | | |
| BB-T07 | I3 | – | `startDate: "tomorrow"` | 400 (body cannot be read) | | |
| BB-T08 | I1 | – | `{title: "   "}` | 422, error on `Title` | | |
| BB-T09 | I1 I2 I4 | – | `{title: "", startDate: "2027-05-02", endDate: "2027-05-01", budget: -1}` | 422 with errors on `Title`, `EndDate` **and** `Budget` | | |
| BB-T10 | I4 boundary | – | `budget: -0.01` | 422, `Budget` | | |
| BB-T11 | V8 | – | `budget: 0` | 201, `budget: 0` (not null) | | |
| BB-T12 | – | no token | `POST /api/trips` | 401 | | |
| BB-T13 | V10 V12 V13 V14 V15 | Alice has trips ending yesterday (Y), today (T), tomorrow (M), and one with no end date (N) | `GET /api/trips` | 200 with T, M and N. Not Y. | | |
| BB-T14 | V11 | as BB-T13 | `GET /api/trips?inactive=true` | 200 with only Y | | |
| BB-T15 | T6 | Alice has active trips starting 2027-06-01, 2027-05-01 and one with no start date | `GET /api/trips` | Order: 2027-05-01, 2027-06-01, then the one without a start date | | |
| BB-T16 | T7 | Bob created a trip and has not invited Alice | `GET /api/trips` with `tokenA` | Bob's trip is not in the list | | |
| BB-T17 | T7 | Alice has no trips | `GET /api/trips` | 200, `[]` | | |
| BB-T18 | – | no token | `GET /api/trips` | 401 | | |

---

## 2. White-box test cases

### 2.1 `TripService.GetTripsForUser` (C#)

```
 1  today = DateOnly.FromDateTime(UtcNow); userTrips = trips.GetForUser(userId)
 D1 (trip.EndDate < today) == inactive      filter, per trip
       EndDate null → comparison is false
 2  OrderBy(StartDate is null).ThenBy(StartDate)
```

Stub: an `ITripGateway` that returns a set list.

| ID | Covers | Gateway returns | `inactive` | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| WB-T01 | D1 true for an ended trip | trip ending yesterday | `true` | the trip | | |
| WB-T02 | D1 false for an ended trip | trip ending yesterday | `false` | empty | | |
| WB-T03 | boundary: ends today | trip ending today | `false` / `true` | included / not included | | |
| WB-T04 | `EndDate` null | trip without end date | `false` / `true` | included / not included | | |
| WB-T05 | sort | start dates 2027-06-01, null, 2027-05-01 | `false` | 2027-05-01, 2027-06-01, null | | |
| WB-T06 | empty | `[]` | `false` | `[]` | | |
| WB-T07 | `Create` | any request | – | Gateway called with the request's values and the caller's id. Result mapped with `ToResponse`. | | |

### 2.2 `CreateTripRequest.Validate` (C#)

| ID | Covers | Expected result | Automated | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-T08 | valid request | true | `CreateTrip_AcceptsValidRequest` | | |
| WB-T09 | one-day trip (end = start) | true | `CreateTrip_AcceptsOneDayTrip` | | |
| WB-T10 | only title | true (null dates are not compared) | `CreateTrip_OnlyTitleIsRequired` | | |
| WB-T11 | title missing | error on `Title` | `CreateTrip_RequiresTitle` | | |
| WB-T12 | end before start | error on `EndDate` | `CreateTrip_RejectsEndBeforeStart` | | |
| WB-T13 | negative budget | error on `Budget` | `CreateTrip_RejectsNegativeBudget` | | |
| WB-T14 | budget `0` | true | – | | |

### 2.3 `TripServiceImpl.createTrip` (Java)

```
 D1 title blank                                ── true ──> INVALID_ARGUMENT "Titel skal udfyldes"            [P1]
 D2 hasBudget && budget < 0                    ── true ──> INVALID_ARGUMENT                                  [P2]
 3  parse start and end (blank → null)
      └─ DateTimeParseException                ──> INVALID_ARGUMENT "Datoer skal have formatet yyyy-MM-dd"   [P3]
 D3 start != null && end != null && end < start ── true ──> INVALID_ARGUMENT                                 [P4]
 4  tripDAO.create(..., hasBudget ? budget : null)
      └─ SQLException 23503                    ──> NOT_FOUND "Bruger findes ikke"                            [P5]
      └─ other SQLException                    ──> INTERNAL                                                  [P6]
 5  onNext(trip)                                                                                            [P7]
```

| ID | Path | Input / stub | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-J01 | P1 | title `"  "` | `INVALID_ARGUMENT`. DAO not called. | | |
| WB-J02 | P2 | budget `-1` | `INVALID_ARGUMENT` | | |
| WB-J03 | D2 false (budget `0`) | budget `0` | Passes on. DAO called with `0.0`, not `null`. | | |
| WB-J04 | D2 false (no budget) | budget not set | DAO called with `null` | | |
| WB-J05 | P3 | start date `"2027-13-01"` | `INVALID_ARGUMENT` "Datoer skal have formatet yyyy-MM-dd" | | |
| WB-J06 | P4 | start `2027-05-02`, end `2027-05-01` | `INVALID_ARGUMENT` | | |
| WB-J07 | D3 false (same day) | start = end | Passes on to DAO | | |
| WB-J08 | D3 false (one date missing) | only end date | Passes on to DAO | | |
| WB-J09 | P5 | DAO throws `23503` | `NOT_FOUND` | | |
| WB-J10 | P6 | DAO throws another state | `INTERNAL` | | |
| WB-J11 | P7 | title `" Berlin "`, destination `" Germany "` | DAO called with trimmed values. `onNext` then `onCompleted`. | | |

### 2.4 Other `TripServiceImpl` methods (Java)

| ID | Method / path | Stub setup | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-J12 | getTrip, trip missing | `findById` empty | `NOT_FOUND` "Rejsen findes ikke" | | |
| WB-J13 | getTrip, not member | trip found, `isMember` false | `PERMISSION_DENIED` | | |
| WB-J14 | getTrip, member | member | `onNext(trip)` | | |
| WB-J15 | getTrip, SQL error | `findById` throws | `INTERNAL` | | |
| WB-J16 | listTripsForUser | DAO returns 0 / 2 trips / throws | empty list / two trips / `INTERNAL` | | |
| WB-J17 | listMembers | not member / member / SQL error | `PERMISSION_DENIED` / members / `INTERNAL` | | |

### 2.5 `TripDAOImpl` (Java, test database)

| ID | Covers | Setup | Call | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| WB-J18 | `create`, commit | user 1 exists | `create(1, "Berlin", "", "", "", "", null)` | One `trips` row with NULL destination, dates and budget. One `trip_members` row for user 1. Returned trip has user 1 as member. | | |
| WB-J19 | `create`, rollback | user 999 does not exist | `create(999, ...)` | `SQLException` 23503. No `trips` row is left (rolled back). | | |
| WB-J20 | `create`, budget | – | budget `0.0` and `1234.5` | Stored as `0.00` and `1234.50` | | |
| WB-J21 | `toTrip`, NULLs | trip with NULL destination, description, dates, budget | `findById` | `""` for text and dates, `hasBudget()` false | | |
| WB-J22 | `findByUser`, sort and membership | user 1 member of trips starting 2027-06-01, NULL, 2027-05-01. User 2 has another trip. | `findByUser(1)` | Three trips, order 2027-05-01, 2027-06-01, NULL. User 2's trip not included. | | |

### 2.6 Coverage summary

| Unit | Covered by |
|---|---|
| `TripService` (filter D1, sort, Create) | WB-T01 – WB-T07 |
| `CreateTripRequest.Validate` | WB-T08 – WB-T14 |
| `TripServiceImpl.createTrip` (P1 – P7) | WB-J01 – WB-J11 |
| `TripServiceImpl` getTrip, listTripsForUser, listMembers | WB-J12 – WB-J17 |
| `TripDAOImpl` | WB-J18 – WB-J22 |

## 3. Observations

- **"Today" is in UTC** (`TripService.GetTripsForUser`). Between midnight and 01:00 or 02:00 Danish time, a trip that ended "yesterday" in Denmark still counts as active. Run BB-T13 and BB-T14 outside those hours, or decide which time zone the app should use.
- **Validation is done twice.** The WebApi and the Java server both check title, dates and budget. The Java checks are only reachable by calling the gRPC server directly (WB-J01 – WB-J08).
