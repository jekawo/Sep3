# Test cases: Activities and votes

Suggest an activity on a trip, see a trip's activities, and upvote or remove the vote.

## Scope

| Layer | Unit under test | File |
|---|---|---|
| C# WebApi | `ActivitiesController` | `C#/WebApi/Controllers/ActivitiesController.cs` |
| C# WebApi | `ActivityService` | `C#/WebApi/Services/ActivityService.cs` |
| C# WebApi | `CreateActivityRequest.Validate`, `UpdateActivityRequest.Validate` | `C#/WebApi/Extensions/RequestExtensions.cs` |
| C# WebApi | `ActivityWithVotes` → model mapping (upvoters), `TripActivity.ToResponse` | `C#/WebApi/Extensions/ProtoMappingExtensions.cs`, `ResponseMappingExtensions.cs` |
| Java gRPC server | `ActivityServiceImpl` | `Java/TagalongJavaServer/src/main/java/tagalong/server/ActivityServiceImpl.java` |
| Java gRPC server | `VoteServiceImpl` | `Java/TagalongJavaServer/src/main/java/tagalong/server/VoteServiceImpl.java` |
| Java gRPC server | `ActivityDAOImpl`, `VoteDAOImpl` | `Java/TagalongJavaServer/src/main/java/tagalong/dao/` |

### Requirements

- A1: A trip member suggests an activity with `POST /api/trips/{tripId}/activities` → 201 with the activity and a `Location` header pointing at `GET /api/activities/{id}`. Only the title is required.
- A2: The end time cannot be before the start time. Equal times are allowed. Both times are on the same date.
- A3: The price per person cannot be negative. `0` is allowed, and no price is allowed.
- A4: `GET /api/trips/{tripId}/activities` lists the trip's activities, oldest first. `GET /api/activities/{id}` gets one.
- A5: `POST /api/activities/{id}/vote` upvotes. Voting again changes nothing. `DELETE /api/activities/{id}/vote` removes the caller's vote and also succeeds when there is no vote.
- A6: Each activity shows `voteCount` (upvotes only), `hasCurrentUserVoted` and `voters` (the users who upvoted).
- A7: Only trip members can add, see and vote on a trip's activities → 403 for others. An unknown trip or activity → 404.
- A8: `PUT /api/activities/{id}` replaces an activity's details → 200 with the updated activity. Only the member who suggested it can change it → 403 for other members. The request holds the whole activity: the title is required, a field left out is cleared, the same time and price rules as A2 and A3 apply, and a link must be an absolute `http` or `https` address.

### Test data

Trip A with Alice and Bob as members, made with `POST /api/trips` and an invite. Carol is not
a member.

---

## 1. Black-box test cases

### 1.1 Equivalence classes

| Input / state | Valid classes | Invalid classes |
|---|---|---|
| Caller and trip | V1: member of an existing trip | I1: not a member; I2: trip does not exist; I3: no token |
| Title | V2: non-empty | I4: empty or spaces |
| Times | V3: none; V4: only one; V5: end after start; V6: end = start | I5: end before start; I6: not a time |
| Price | V7: not given; V8: `0`; V9: positive with decimals | I7: negative |
| Activity id | V10: existing activity on a trip the caller is in | I8: does not exist; I9: on a trip the caller is not in; I10: not a number |
| Vote state | V11: no vote; V12: caller has upvoted; V13: another member has upvoted | |

### 1.2 Boundary values

| Variable | Boundaries tested |
|---|---|
| End time vs start time | one minute before (invalid), same (valid), one minute after (valid) |
| Price | `-0.01` (invalid), `0` (valid), `0.01` (valid) |
| Votes on one activity by one user | 0, 1, a second upvote (still 1) |

### 1.3 Test cases

All requests use `tokenA` unless stated.

| ID | Classes | Precondition | Input | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| BB-AC01 | V1 V2 V3 V7 | – | `POST /api/trips/{tripA}/activities` `{title: "Museum"}` | 201. `Location` ends in `/api/activities/{id}`. Body: title "Museum", `suggestedBy` Alice, `voteCount: 0`, `hasCurrentUserVoted: false`, `voters: []`, no price, no date or times. | | |
| BB-AC02 | V5 V9 | – | `{title: "Dinner", description: "Pasta", date: "2027-05-02", startTime: "19:00", endTime: "21:30", location: "Trastevere", pricePerPerson: 250.50, category: "Food"}` | 201 with every value returned as sent | | |
| BB-AC03 | V6 | – | `startTime` = `endTime` = `"10:00"` | 201 | | |
| BB-AC04 | V4 | – | only `startTime: "10:00"` | 201 | | |
| BB-AC05 | I5 boundary | – | `startTime: "10:00", endTime: "09:59"` | 422, error on `EndTime` | | |
| BB-AC06 | I6 | – | `startTime: "25:00"` | 400 | | |
| BB-AC07 | I4 | – | `{title: ""}` | 422, `Title` | | |
| BB-AC08 | I7 boundary | – | `pricePerPerson: -0.01` | 422, `PricePerPerson` | | |
| BB-AC09 | V8 | – | `pricePerPerson: 0` | 201, `pricePerPerson: 0` (not null) | | |
| BB-AC10 | I1 | – | as BB-AC01 with `tokenC` | 403 | | |
| BB-AC11 | I2 | no trip 999999 | `POST /api/trips/999999/activities` | 404 | | |
| BB-AC12 | I3 | – | no token | 401 | | |
| BB-AC13 | A4 | "Museum" then "Dinner" added | `GET /api/trips/{tripA}/activities` | 200, `[Museum, Dinner]` in that order | | |
| BB-AC14 | A4 | trip with no activities | `GET /api/trips/{tripB}/activities` | 200, `[]` | | |
| BB-AC15 | I1 | – | `GET /api/trips/{tripA}/activities` with `tokenC` | 403 | | |
| BB-AC16 | V10 | – | `GET /api/activities/{museum}` | 200, the activity | | |
| BB-AC17 | I8 | – | `GET /api/activities/999999` | 404 | | |
| BB-AC18 | I9 | – | `GET /api/activities/{museum}` with `tokenC` | 403 | | |
| BB-AC19 | I10 | – | `GET /api/activities/abc` | 404 | | |
| BB-AC20 | V11 → V12 | Alice has not voted | `POST /api/activities/{museum}/vote` | 200. `voteCount: 1`, `hasCurrentUserVoted: true`, `voters: [Alice]` | | |
| BB-AC21 | V12, boundary | Alice already upvoted | vote again | 200. `voteCount` still 1 | | |
| BB-AC22 | V13 | Alice upvoted | `GET /api/activities/{museum}` with `tokenB` | `voteCount: 1`, `hasCurrentUserVoted: false` (for Bob), `voters: [Alice]` | | |
| BB-AC23 | V13 | Alice upvoted | Bob votes | `voteCount: 2`, voters Alice and Bob | | |
| BB-AC24 | V12 → V11 | Alice upvoted | `DELETE /api/activities/{museum}/vote` | 200. Alice gone from `voters`, `hasCurrentUserVoted: false` | | |
| BB-AC25 | V11 | Alice has no vote | `DELETE` vote | 200, nothing changes | | |
| BB-AC26 | I8 | – | `POST /api/activities/999999/vote` | 404 | | |
| BB-AC27 | I9 | – | `POST /api/activities/{museum}/vote` with `tokenC` | 403 | | |
| BB-AC28 | A8 | Alice suggested Museum | `PUT /api/activities/{museum}` `{title: "Art museum", pricePerPerson: 120, link: "https://example.com/museum"}` | 200 with the new title, price and link. `GET` shows the same. Votes are kept. | | |
| BB-AC29 | A8 | Museum has start 10:00, end 12:00 | `PUT` `{title: "Museum", startTime: "13:00", endTime: "12:00"}` | 422, error on `EndTime` | | |
| BB-AC30 | A8 | – | `PUT` `{title: "Museum", pricePerPerson: -1}` | 422, `PricePerPerson` | | |
| BB-AC31 | A8 I9 | – | `PUT /api/activities/{museum}` with `tokenC` (not a member) | 403 | | |
| BB-AC32 | A8 | Alice suggested Museum | `PUT /api/activities/{museum}` `{title: "Museum"}` with `tokenB` (a member, not the creator) | 403, "Only the creator of the activity can edit the activity" | | |
| BB-AC33 | A8 | – | `PUT` `{}` or `{title: "  "}` | 422, `Title` | | |
| BB-AC34 | A8 | – | `PUT` with link `ftp://x.dk`, then `example.com`, then `https://` | 422, `Link` each time | | |
| BB-AC35 | A8 | Museum has a description, date and price | `PUT` `{title: "Museum"}` | 200. Description, date and price are now empty (the request replaces the whole activity) | | |
| BB-AC36 | A8 I8 | – | `PUT /api/activities/999999` `{title: "X"}` | 404 | | |
| BB-AC37 | A8 boundary | – | `PUT` `{title: "Museum", startTime: "10:00", endTime: "10:00", pricePerPerson: 0}` | 200 (equal times and a price of 0 are allowed) | | |

---

## 2. White-box test cases

### 2.1 `ActivityServiceImpl.createActivity` (Java)

```
 D1 title blank                                    ── true ──> INVALID_ARGUMENT              [P1]
 D2 hasPrice && price < 0                          ── true ──> INVALID_ARGUMENT              [P2]
 D3 date not blank → LocalDate.parse
 4  start = parseTime(startTime); end = parseTime(endTime)
      └─ DateTimeParseException                    ──> INVALID_ARGUMENT                     [P3]
 D4 start != null && end != null && end < start    ── true ──> INVALID_ARGUMENT             [P4]
 5  tripAccess.checkMember(tripId, userId)
      └─ NOT_FOUND / PERMISSION_DENIED             ──> passed on                            [P5]
 6  activityDAO.create(request)
      └─ SQLException                              ──> INTERNAL                             [P6]
 7  onNext(activity)                                                                        [P7]
```

| ID | Path | Input / stub | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-J01 | P1 | title `" "` | `INVALID_ARGUMENT` "Titel skal udfyldes". Nothing else called. | | |
| WB-J02 | P2 | price `-1` | `INVALID_ARGUMENT` "Prisen kan ikke være negativ" | | |
| WB-J03 | D2 false | price `0`; no price | Passes on | | |
| WB-J04 | P3, date | date `"2027-02-30"` | `INVALID_ARGUMENT` "Dato skal være yyyy-MM-dd og tidspunkter HH:mm" | | |
| WB-J05 | P3, time | start `"7pm"` | same as WB-J04 | | |
| WB-J06 | D3 false | date `""` | No parse, passes on | | |
| WB-J07 | P4 | start `10:00`, end `09:59` | `INVALID_ARGUMENT` "Sluttidspunktet kan ikke ligge før starttidspunktet" | | |
| WB-J08 | D4 false | equal times; only one time | Passes on | | |
| WB-J09 | P5 | `findById(trip)` empty / `isMember` false | `NOT_FOUND` / `PERMISSION_DENIED`. DAO `create` not called. | | |
| WB-J10 | P6 | `create` throws | `INTERNAL` | | |
| WB-J11 | P7 | all valid | `onNext(activity)`, `onCompleted` | | |

### 2.2 `ActivityServiceImpl.getActivity` and `listActivities` (Java)

| ID | Method / path | Stub setup | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-J12 | getActivity, not found | `findById` empty | `NOT_FOUND` "Aktiviteten findes ikke". `checkMember` not called. | | |
| WB-J13 | getActivity, not member | activity on trip 5, caller not member | `PERMISSION_DENIED` | | |
| WB-J14 | getActivity, success | member | `ActivityWithVotes` with `voteDAO.getVotes(id, caller)` | | |
| WB-J15 | getActivity, SQL error | `findById` throws | `INTERNAL` | | |
| WB-J16 | listActivities, loop 0 | member, `findByTrip` returns `[]` | empty response | | |
| WB-J17 | listActivities, loop many | member, two activities | two entries, each with its own votes, `getVotes` called twice | | |
| WB-J18 | listActivities, not member / SQL error | | `PERMISSION_DENIED` / `INTERNAL` | | |

### 2.3 `VoteServiceImpl` (Java)

```
setVote:
 D1 value not UP and not DOWN       ── true ──> INVALID_ARGUMENT            [P1]
 2  checkAccess: activity missing   ──> NOT_FOUND                           [P2]
                 not member         ──> PERMISSION_DENIED                   [P3]
 3  voteDAO.setVote; onNext(getVotes)                                       [P4]
      └─ SQLException               ──> INTERNAL                            [P5]
removeVote: checkAccess as above, then removeVote and getVotes
```

| ID | Method / path | Input / stub | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-J19 | setVote P1 | value `VOTE_VALUE_UNSPECIFIED` (0) | `INVALID_ARGUMENT`. Nothing else called. | | |
| WB-J20 | setVote P2 | activity missing | `NOT_FOUND` | | |
| WB-J21 | setVote P3 | not member | `PERMISSION_DENIED`. `setVote` not called. | | |
| WB-J22 | setVote P4, UP | member | `setVote(activity, user, UP)`, response is `getVotes(activity, user)` | | |
| WB-J23 | setVote P4, DOWN | member | `setVote(..., DOWN)` | | |
| WB-J24 | setVote P5 | `setVote` throws | `INTERNAL` | | |
| WB-J25 | removeVote | missing / not member / member / SQL error | `NOT_FOUND` / `PERMISSION_DENIED` / `removeVote` then votes / `INTERNAL` | | |

### 2.4 DAOs (Java, test database)

| ID | Unit | Setup | Call | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| WB-J26 | `VoteDAOImpl.setVote` insert, then update | no vote | `setVote(UP)`, then `setVote(DOWN)` | One `votes` row, value `1`, then `-1` (upsert, no second row) | | |
| WB-J27 | `VoteDAOImpl.getVotes`, loop 0 | no votes | `getVotes(a, 1)` | upvotes 0, downvotes 0, score 0, `my_vote` not set, no entries | | |
| WB-J28 | `getVotes`, both branches | user 1 UP, user 2 DOWN, user 3 UP | `getVotes(a, 2)` | upvotes 2, downvotes 1, score 1, `my_vote` DOWN, three entries in vote order | | |
| WB-J29 | `getVotes`, caller has not voted | as WB-J28 | `getVotes(a, 4)` | `my_vote` not set | | |
| WB-J30 | `VoteDAOImpl.removeVote` | vote exists / no vote | `removeVote` | row deleted / no error | | |
| WB-J31 | `ActivityDAOImpl.create` NULLs | request with no price, empty date and times | `create` | Row has NULL price, date and times. Returned activity has `hasPricePerPerson()` false and `""` for date and times. | | |
| WB-J32 | `ActivityDAOImpl.create` price `0` | price `0` | `create` | `hasPricePerPerson()` true, value 0 | | |
| WB-J33 | `ActivityDAOImpl.findByTrip` order | three activities created in order | `findByTrip` | Returned in creation order | | |

### 2.5 `ActivityService` (C#)

`Update`:

```
 1  activity = activities.GetById(userId, activityId)     (404 / 403 come from here)
 2  copy every field from the request onto the activity (empty fields clear the value)
 3  activities.Update(userId, activity)                   (403 "only the creator" and 422 come from here)
 4  return GetById(userId, activityId)                    (the stored activity, with votes)  [P1]
```

The method has no decisions of its own: validation is done by `UpdateActivityRequest.Validate`
in the controller and again by `ActivityValidator` in the Java server.

Stubs: `IActivityGateway`, `IVoteGateway`.

| ID | Method / path | Stub setup | Input | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| WB-C01 | Update P1 | activity with old values | every field new, including the link | `Update` called with all new values. The result is a second `GetById`, not the edited object. | | |
| WB-C02 | Update, fields left out | activity with description, date and price | only a title | `Update` called with description, date, times and price set to null | | |
| WB-C03 | Update, price `0` | price 100 | price 0 | `Update` called with price 0 | | |
| WB-C04 | Update, user id | – | caller 9 | `GetById(9, id)` and `Update(9, …)`: the caller is passed on so Java can check the creator | | |
| WB-C05 | Update, `Update` throws | `Update` throws `RpcException(PermissionDenied)` | | Exception passed on, `GetById` called only once | | |
| WB-C06 | Update, gateway throws | `GetById` throws `RpcException(NotFound)` | | Exception passed on, `Update` not called | | |
| WB-C07 | Upvote | | | `votes.Upvote(user, activity)` then `GetById`. Response from `GetById`. | | |
| WB-C08 | RemoveVote | | | `votes.Remove` then `GetById` | | |
| WB-C09 | GetForTrip | gateway returns 0 / 2 activities | | 0 / 2 responses, mapped for the caller | | |
| WB-C10 | Add | | full request | Gateway gets `tripId` from the route and every request field | | |

### 2.6 Validation and mapping (C#)

| ID | Unit | Covers | Expected result | Automated | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| WB-C11 | `CreateActivityRequest.Validate` | only title | true | `CreateActivity_OnlyTitleIsRequired` | | |
| WB-C12 | `CreateActivityRequest.Validate` | title missing | `Title` | `CreateActivity_RequiresTitle` | | |
| WB-C13 | `CreateActivityRequest.Validate` | end before start | `EndTime` | `CreateActivity_RejectsEndBeforeStart` | | |
| WB-C14 | `CreateActivityRequest.Validate` | negative price | `PricePerPerson` | `CreateActivity_RejectsNegativePrice` | | |
| WB-C15 | `CreateActivityRequest.Validate` | equal times; price 0 | true | – | | |
| WB-C16 | `UpdateActivityRequest.Validate` | title missing; only title; end before start; time order cases; negative price | error; true; error; as named; error | `UpdateActivity_RequiresTitle`, `_OnlyTitleIsRequired`, `_RejectsEndBeforeStart`, `_ValidatesTimeOrder`, `_RejectsNegativePrice` | | |
| WB-C17 | `UpdateActivityRequest.Validate` (link) | `ftp://x`, `example.com`, `https://`; `https://example.com`; empty or null | error; true; true | `UpdateActivity_RejectsInvalidLink`, `_AcceptsValidLink`, `_AcceptsEmptyLink` | | |
| WB-C18 | `ActivityWithVotes.ToModel` | votes UP, DOWN, UP | Two upvoters | `ActivityWithVotes_OnlyCountsUpvotes` | | |
| WB-C19 | `TripActivity.ToResponse(userId)` | caller in upvoters / not in upvoters | `HasCurrentUserVoted` true / false, `VoteCount` = upvoters | – | | |
| WB-C20 | Proto mapping | empty strings, price 0 | null values, price kept | `Activity_ReadsEmptyValuesAsNull`, `Activity_KeepsAPriceOfZero` | | |

### 2.7 Coverage summary

| Unit | Covered by |
|---|---|
| `ActivityServiceImpl` (create P1–P7, get, list) | WB-J01 – WB-J18 |
| `VoteServiceImpl` | WB-J19 – WB-J25 |
| `VoteDAOImpl`, `ActivityDAOImpl` | WB-J26 – WB-J33 |
| `ActivityService` | WB-C01 – WB-C10 |
| Validation and mapping | WB-C11 – WB-C20 |

## 3. Observations

- **`PUT` replaces the whole activity (BB-AC35).** A client that sends only the changed fields clears the rest. The Blazor edit page sends every field, so it is safe, but other clients must do the same.
- **Java's `updateActivity` has no white-box cases here yet.** Its branches are: activity missing → `NOT_FOUND`; not a member → `PERMISSION_DENIED`; not the creator → `PERMISSION_DENIED`; each `ActivityValidator` rule → `INVALID_ARGUMENT`; price set or cleared; SQL error → `INTERNAL`. BB-AC28 – BB-AC37 cover them from the outside.
- **Downvotes can't be cast through the API.** The Java server stores downvotes, but the API only has upvote and remove. Downvotes only show up in white-box tests (WB-J23, WB-J28) and are left out of `voteCount`.
- **The activity is looked up before the membership check.** A non-member gets 404 for a missing activity and 403 for an existing one, so they can tell which activity ids exist. That is common and probably fine, but it's a choice.
