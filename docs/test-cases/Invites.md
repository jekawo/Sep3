# Test cases: Invites

Invite people to a trip with a shareable link, or directly by username or email, and answer
direct invites.

## Scope

| Layer | Unit under test | File |
|---|---|---|
| C# WebApi | `InvitesController` (links, direct) | `C#/WebApi/Controllers/InvitesController.cs` |
| C# WebApi | `UsersController` (pending, accept, decline) | `C#/WebApi/Controllers/UsersController.cs` |
| C# WebApi | `InviteService` | `C#/WebApi/Services/InviteService.cs` |
| C# WebApi | `CreateInviteLinkRequest`, `AcceptInviteLinkRequest`, `CreateDirectInviteRequest` validation | `C#/WebApi/Extensions/RequestExtensions.cs` |
| C# WebApi | `InviteTokenGenerator` | `C#/WebApi/Helpers/InviteTokenGenerator.cs` |
| Java gRPC server | `InviteServiceImpl` | `Java/TagalongJavaServer/src/main/java/tagalong/server/InviteServiceImpl.java` |
| Java gRPC server | `InviteLinkDAOImpl`, `DirectInviteDAOImpl` | `Java/TagalongJavaServer/src/main/java/tagalong/dao/` |

### Requirements

- I1: A trip member creates an invite link: `POST /api/invites/links` `{tripId, validDays?}` → 201 with an unguessable token and an expiry. `validDays` is 1–365. Left out, it is 7.
- I2: Any logged-in user with the token joins the trip: `POST /api/invites/links/accept` `{token}` → 200 with the trip. Joining a trip you're already in also succeeds.
- I3: An unknown token → 404. An expired link → 409.
- I4: A trip member invites people directly: `POST /api/invites/direct` `{tripId, recipients, validDays?}` → 201 with one invite per person. A person can be invited by username **or** email (a recipient with `@` is an email), matched ignoring case. Naming the same person twice in one request, also by both username and email, gives one invite.
- I10: Only people who are on the platform can be invited directly → otherwise 404 "Person not found: …".
- I11: The same person cannot be invited again while they have an open invite to the trip, whether by username or email → 409 "… has already been invited". Someone already on the trip, including yourself, cannot be invited → 409 "… is already on the trip". After a decline or an expiry they can be invited again.
- I12: A direct invite is open until the trip's last day is over (00:00 UTC the next day). A trip that has ended cannot send invites → 409. For a trip without an end date the invite lasts `validDays` (default 7).
- I13: If any recipient breaks I10 or I11, nothing is sent to anyone.
- I14: Each person who is invited gets one "You have been invited to a trip" notification. A refused invite sends none.
- I5: The invited user sees their open invites: `GET /api/users/invites/pending`. One entry per trip, even when invited both by username and by email. Expired invites, answered invites and trips the user has already joined are not shown.
- I6: Accept → 200 with the trip and the user becomes a member: `POST /api/users/invites/{id}/accept`. Decline → 204: `POST /api/users/invites/{id}/decline`. Declining removes all the user's open invites to that trip.
- I7: An invite that doesn't exist, belongs to someone else or was already answered → 404 for both accept and decline. An expired invite → 409 on accept.
- I8: Inviting someone again after they declined, or after their invite expired, opens an invite again.
- I9: Only members can create links and direct invites → 403. An unknown trip → 404.

### Test data

Trip A with Alice as the only member, without an end date unless a case says otherwise. Bob and
Carol are registered (`bob@example.com`, `carol@example.com`) and not members.

---

## 1. Black-box test cases

### 1.1 Equivalence classes

| Input / state | Valid classes | Invalid classes |
|---|---|---|
| Caller and trip (create) | V1: member of an existing trip | X1: not a member; X2: trip does not exist; X3: `tripId` 0 or negative; X4: no token |
| `validDays` | V2: left out (7); V3: 1–365 | X5: 0 or negative; X6: over 365 |
| Link token (accept) | V4: valid and not expired | X7: empty; X8: unknown; X9: expired |
| Caller when accepting a link | V5: not a member yet; V6: already a member | |
| Recipients | V7: username; V8: email; V9: mixed case; V10: the same person twice in one request | X10: empty list; X11: `null`; X12: blank entry; X13: contains `@` but not an email; X18: nobody on the platform; X19: already on the trip; X20: yourself; X21: has an open invite |
| Trip dates (direct invite) | V12: ends in the future; V13: ends today; V14: no end date | X22: ended |
| Direct invite id (answer) | V11: own, open, not expired | X14: unknown; X15: someone else's; X16: already answered; X17: expired |

### 1.2 Boundary values

| Variable | Boundaries tested |
|---|---|
| `validDays` | 0 and 366 (invalid), 1 and 365 (valid) |
| Invite age | just before expiry (valid), just after expiry (409) |
| Recipients | 0 (invalid), 1, several |
| Trip's last day | yesterday (cannot invite), today (can, expires at midnight UTC), later |

### 1.3 Test cases: invite links

| ID | Classes | Precondition | Input | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| BB-I01 | V1 V2 | – | `POST /api/invites/links` `{tripId: tripA}`, `tokenA` | 201. `token` is at least 43 characters, has no `+`, `/` or `=`, and `expiresAt` ≈ now + 7 days (UTC) | | |
| BB-I02 | V3 boundary | – | `validDays: 1`, then `365` | 201, expiry ≈ now + 1 day, then + 365 days | | |
| BB-I03 | X5 boundary | – | `validDays: 0` | 422, `ValidDays` | | |
| BB-I04 | X6 boundary | – | `validDays: 366` | 422, `ValidDays` | | |
| BB-I05 | X3 | – | `tripId: 0` | 422, `TripId` | | |
| BB-I06 | X2 | – | `tripId: 999999` | 404 | | |
| BB-I07 | X1 | – | `{tripId: tripA}`, `tokenB` | 403 | | |
| BB-I08 | X4 | – | no token | 401 | | |
| BB-I09 | I1 | – | create two links | Two different tokens | | |
| BB-I10 | V4 V5 | link L from BB-I01 | `POST /api/invites/links/accept` `{token: L}`, `tokenB` | 200 with trip A. Bob is now in `members`, and trip A is in Bob's `GET /api/trips`. | | |
| BB-I11 | V6 | Bob already joined | accept L again with `tokenB` | 200 with trip A. Bob is listed once. | | |
| BB-I12 | I2 | – | accept L with `tokenC` | 200. One link works for several people. | | |
| BB-I13 | X7 | – | `{token: ""}` | 422, `Token` | | |
| BB-I14 | X8 | – | `{token: "unknown"}` | 404 | | |
| BB-I15 | X9 | link with `expires_at` set to yesterday in the database | accept | 409 "The invitation has expired" | | |
| BB-I16 | X4 | – | accept without a token | 401 | | |

### 1.4 Test cases: direct invites

| ID | Classes | Precondition | Input | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| BB-I17 | V1 V7 V14 | – | `POST /api/invites/direct` `{tripId: tripA, recipients: ["bob"]}`, `tokenA` | 201 with one invite to `bob`, expiry ≈ now + 7 days (trip A has no end date) | | |
| BB-I18 | V8 | Carol has no invite | `recipients: ["carol@example.com"]` | 201, one invite. Carol sees it in her pending list. | | |
| BB-I19 | V9 V10 | Bob has no invite | `recipients: ["Bob", " bob ", "BOB@example.com"]` | 201 with **one** invite, recipient `bob`. Bob gets one notification. | | |
| BB-I20 | X10 | – | `recipients: []` | 422, `Recipients` | | |
| BB-I21 | X11 | – | `recipients: null` | 422, `Recipients` | | |
| BB-I22 | X12 | – | `recipients: ["bob", "  "]` | 422, `Recipients` | | |
| BB-I23 | X13 | – | `recipients: ["bob@"]` | 422, `Recipients` | | |
| BB-I24 | X5 X6 X3 | – | `validDays: 0`, `366`, `tripId: 0` | 422 each | | |
| BB-I25 | X1 | – | invite from `tokenB` (not a member) | 403 | | |
| BB-I26 | X2 | – | `tripId: 999999` | 404 | | |
| BB-I27 | X18 | – | `recipients: ["nobody123"]`, then `["ghost@example.com"]` | 404 "Person not found: nobody123", then "Person not found: ghost@example.com" | | |
| BB-I28 | X21 | Bob has an open invite sent to `bob` | invite `"bob"` again, then `"bob@example.com"` | 409 "bob has already been invited", then "bob@example.com has already been invited". Bob still has one pending entry and one notification. | | |
| BB-I29 | I5 | Bob has no invites | pending | 200, `[]` | | |
| BB-I30 | I5 X17 | Bob's only invite has expired | pending | 200, `[]` | | |
| BB-I31 | I5 | Bob joined trip A by link while also having a direct invite | pending | Trip A is not listed | | |
| BB-I32 | V11 | Bob has invite D to trip A | `POST /api/users/invites/{D}/accept`, `tokenB` | 200 with trip A. Bob is a member. D is no longer pending. | | |
| BB-I33 | X16 | D was accepted | accept D again | 404 | | |
| BB-I34 | X15 | D is Bob's | accept D with `tokenC` | 404 (the same answer as an unknown invite) | | |
| BB-I35 | X14 | – | accept invite `999999` | 404 | | |
| BB-I36 | X17 | Bob's invite D has expired | accept D | 409 | | |
| BB-I37 | V11 | Bob has an invite to trip A sent to his email | `POST /api/users/invites/{D}/decline` | 204. Bob's pending list no longer shows trip A. | | |
| BB-I38 | X16 | D was declined | decline D again | 404 | | |
| BB-I39 | X15 | D is Bob's | decline D with `tokenC` | 404 | | |
| BB-I40 | I8 | Bob declined trip A | Alice invites `"bob"` again | 201. Bob's pending list shows trip A again. | | |
| BB-I40a | I8 | Bob's invite has expired | Alice invites `"bob"` again | 201. Bob's pending list shows trip A. | | |
| BB-I40b | X19 | Bob is on trip A | invite `"bob"` | 409 "bob is already on the trip". No notification. | | |
| BB-I40c | X20 | – | Alice invites `"alice"` | 409 "alice is already on the trip". No notification. | | |
| BB-I40d | I13 | Carol has no invite | `recipients: ["carol", "nobody123"]` | 404 "Person not found: nobody123". Carol gets no invite and no notification. | | |
| BB-I40e | V12 | trip ending in 60 days | invite `"bob"` | 201, `expiresAt` is 00:00 UTC on the day after the end date | | |
| BB-I40f | V13 boundary | trip ending today | invite `"bob"` | 201, `expiresAt` is 00:00 UTC tomorrow | | |
| BB-I40g | X22 boundary | trip that ended yesterday | invite `"bob"` | 409 "The trip has ended, so nobody can be invited to it" | | |
| BB-I40h | V14 V3 | trip without an end date | invite `"bob"` with `validDays: 30` | 201, expiry ≈ now + 30 days | | |
| BB-I40i | V12 | trip ending in 60 days | invite `"bob"` with `validDays: 1` | 201, expiry still follows the trip's end date | | |
| BB-I40j | I14 | – | invite `["bob", "carol"]` | Bob and Carol each get exactly one notification | | |
| BB-I41 | – | – | `POST /api/users/invites/abc/accept` | 404 (route does not match) | | |

---

## 2. White-box test cases

### 2.1 `InviteServiceImpl` helpers (Java)

```
expiresAt(requestedDays):
 D1 requestedDays == 0                        ── true ──> validDays = 7
 D2 validDays < 0 || validDays > 365          ── true ──> throw INVALID_ARGUMENT
 3  return now + validDays

checkNotExpired(expiresAtSeconds):
 D3 expiresAtSeconds < now                    ── true ──> throw FAILED_PRECONDITION
```

| ID | Covers | Input | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-J01 | D1 true | `valid_days = 0` | Link stored with expiry ≈ now + 7 days | | |
| WB-J02 | D2 true (low) | `-1` | `INVALID_ARGUMENT` "valid_days must be between 1 and 365". DAO not called. | | |
| WB-J03 | D2 true (high) | `366` | `INVALID_ARGUMENT` | | |
| WB-J04 | D2 false (boundaries) | `1`, `365` | Expiry ≈ now + 1 day / + 365 days | | |
| WB-J05 | D3 true | link that expired 1 second ago | `FAILED_PRECONDITION` "The invitation has expired" | | |
| WB-J06 | D3 false (boundary) | link expiring in the current second | Accepted | | |

### 2.2 `InviteServiceImpl.createInviteLink` and `acceptInviteLink` (Java)

```
createInviteLink:
 D1 token blank                        ── true ──> INVALID_ARGUMENT                           [P1]
 2  expiresAt(validDays)               ── invalid ──> INVALID_ARGUMENT                        [P2]
 3  checkMember                        ── NOT_FOUND / PERMISSION_DENIED                       [P3]
 4  inviteLinkDAO.create
      └─ SQLException 23505            ──> ALREADY_EXISTS "Token is already in use"           [P4]
      └─ other SQLException            ──> INTERNAL                                           [P5]
 5  onNext(link)                                                                              [P6]

acceptInviteLink:
 D1 token blank                        ── true ──> INVALID_ARGUMENT                           [P7]
 2  findByToken                        ── empty ──> NOT_FOUND "The invitation does not exist" [P8]
 3  checkNotExpired                    ── expired ──> FAILED_PRECONDITION                     [P9]
 4  tripDAO.addMember
      └─ SQLException 23503            ──> NOT_FOUND "The user does not exist"                [P10]
      └─ other SQLException            ──> INTERNAL                                           [P11]
 5  onNext(trip)                                                                              [P12]
```

| ID | Path | Stub setup | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-J07 | P1 | token `""` | `INVALID_ARGUMENT`. Nothing else called. | | |
| WB-J08 | P2 | `valid_days = 400` | `INVALID_ARGUMENT`. `checkMember` not called. | | |
| WB-J09 | P3 | trip missing / not member | `NOT_FOUND` / `PERMISSION_DENIED`. DAO not called. | | |
| WB-J10 | P4 | DAO throws `23505` | `ALREADY_EXISTS` | | |
| WB-J11 | P5 | DAO throws another state | `INTERNAL` | | |
| WB-J12 | P6 | all valid | `onNext(link)` with the DAO's link | | |
| WB-J13 | P7 | token `""` | `INVALID_ARGUMENT` | | |
| WB-J14 | P8 | `findByToken` empty | `NOT_FOUND`. `addMember` not called. | | |
| WB-J15 | P9 | link expired | `FAILED_PRECONDITION`. `addMember` not called. | | |
| WB-J16 | P10 | `addMember` throws `23503` | `NOT_FOUND` "The user does not exist" | | |
| WB-J17 | P11 | `addMember` throws another state | `INTERNAL` | | |
| WB-J18 | P12 | all valid | `addMember(link.tripId, userId)`, then `onNext(findById(link.tripId))` | | |

### 2.3 `InviteServiceImpl` direct invites (Java)

```
createDirectInvites:
 1  recipients = trim, lowercase, drop empty, distinct
 D1 recipients empty                  ── true ──> INVALID_ARGUMENT                         [P1]
 2  expiresAt(validDays); checkMember ── errors passed on                                  [P2]
 3  directInviteExpiry(trip):
 E1   trip has no end date            ── true ──> the validDays expiry
 E2   end date + 1 day <= now         ── true ──> FAILED_PRECONDITION "The trip has ended" [P10]
                                      ── false ─> expires at the end of the last day
 4  checkInvitable(recipients):
 C1   recipient is no user            ── collected; any ──> NOT_FOUND "Person not found"   [P11]
 C2   person already a member         ── true ──> ALREADY_EXISTS "is already on the trip"  [P12]
 C3   person has an open invite       ── true ──> ALREADY_EXISTS "has already been invited"[P13]
      one recipient is kept per user id
 5  directInviteDAO.create            ── SQLException ──> INTERNAL                         [P3]
 6  onNext(invites)                                                                        [P4]

listPendingInvites:   loop over pending invites, each filled with its trip      0 / many

acceptDirectInvite:
 1  findUnanswered(inviteId, userId)  ── empty ──> NOT_FOUND                               [P5]
 2  checkNotExpired                   ── expired ──> FAILED_PRECONDITION                   [P6]
 3  accept(tripId, userId); onNext(trip)                                                   [P7]

declineDirectInvite:
 D2 !decline(inviteId, userId)        ── true ──> NOT_FOUND                                [P8]
                                      ── false ─> Empty                                    [P9]
```

| ID | Path | Input / stub | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-J19 | P1 | recipients `["", "  "]` | `INVALID_ARGUMENT` "There must be at least one recipient" | | |
| WB-J20 | recipient cleaning | `[" Bob ", "bob", "Carol@Example.com"]`, both users exist | DAO `create` called with `["bob", "carol@example.com"]` | | |
| WB-J21 | P2 | not member | `PERMISSION_DENIED`. DAO not called. | | |
| WB-J22 | P3 | DAO throws | `INTERNAL` | | |
| WB-J23 | P4 | DAO returns 2 invites | Response has both | | |
| WB-J24 | listPending, loop 0 | DAO returns `[]` | Empty response | | |
| WB-J25 | listPending, loop many | DAO returns 2 invites with only trip ids | Each invite's `trip` is replaced with the full trip from `tripDAO.findById` | | |
| WB-J26 | listPending, SQL error | DAO throws | `INTERNAL` | | |
| WB-J27 | P5 | `findUnanswered` empty | `NOT_FOUND` "The invitation does not exist". `accept` not called. | | |
| WB-J28 | P6 | invite expired | `FAILED_PRECONDITION`. `accept` not called. | | |
| WB-J29 | P7 | valid | `accept(invite.tripId, userId)`, then the trip | | |
| WB-J30 | P8 | `decline` returns false | `NOT_FOUND` | | |
| WB-J31 | P9 | `decline` returns true | `Empty` | | |
| WB-J32 | accept / decline SQL error | DAO throws | `INTERNAL` | | |
| WB-J43 | E1 | trip with empty end date, `valid_days = 0` | `create` gets an expiry ≈ now + 7 days | | |
| WB-J44 | E2 false | trip ends 2030-12-07 | `create` gets 2030-12-08T00:00:00Z | | |
| WB-J45 | E2 boundary | trip ends today / ended yesterday | expiry is tomorrow 00:00 UTC / P10, `create` not called | | |
| WB-J46 | P11 | `findCredentialsByLogin` empty for two of three recipients | `NOT_FOUND` "Person not found: x, y". `create` not called. | | |
| WB-J47 | one per person | `bob` and `bob@example.com` resolve to the same user id | `create` called with `["bob"]` only | | |
| WB-J48 | P12 | `isMember` true | `ALREADY_EXISTS` "bob is already on the trip". `create` not called. | | |
| WB-J49 | P13 | `hasOpenInvite` true | `ALREADY_EXISTS` "bob has already been invited". `create` not called. | | |
| WB-J50 | C1 before C2 | one recipient unknown, another already a member | P11 (unknown people are reported first) | | |

### 2.4 `DirectInviteDAOImpl` (Java, test database)

| ID | Covers | Setup | Call | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| WB-J33 | `create`, insert | no invites | `create(trip, alice, ["bob", "carol"], exp)` | Two rows, status PENDING, ids returned | | |
| WB-J34 | `create`, conflict upsert | `bob`'s invite to trip is DECLINED | `create(trip, alice, ["bob"], exp2)` | Same row: status PENDING, new `expires_at` and `created_at` | | |
| WB-J35 | `create`, rollback | make the second insert fail, for example with a temporary `CHECK (recipient <> 'fail')` constraint | `create(trip, alice, ["bob", "fail"], exp)` | `SQLException`. No row for `bob` either. | | |
| WB-J36 | `findPendingForUser`, DISTINCT ON | Bob invited to trip by `bob` and by `bob@example.com` | `findPendingForUser(bob)` | One row, the newest | | |
| WB-J37 | `findPendingForUser`, filters | one expired, one DECLINED, one for a trip Bob is in, one valid | `findPendingForUser(bob)` | Only the valid one | | |
| WB-J38 | `findUnanswered`, matches | invite to `BOB@example.com` stored lowercased | `findUnanswered(id, bob)` | Found | | |
| WB-J39 | `findUnanswered`, wrong user / answered | Carol's id; accepted invite | `findUnanswered` | empty, empty | | |
| WB-J40 | `accept` | two open invites for Bob to trip | `accept(trip, bob)` | Both ACCEPTED, Bob in `trip_members`, in one transaction | | |
| WB-J41 | `accept`, already a member | Bob already a member | `accept` | No error (`ON CONFLICT DO NOTHING`) | | |
| WB-J42 | `decline` true / false | two open invites for Bob to trip / unknown id | `decline(id, bob)` | `true`, both DECLINED / `false` | | |
| WB-J51 | `hasOpenInvite`, by email | open invite sent to `bob@example.com` | `hasOpenInvite(trip, bob)` | true | | |
| WB-J52 | `hasOpenInvite`, filters | expired invite; DECLINED invite; open invite to another trip; open invite to Carol | `hasOpenInvite(trip, bob)` | false in each | | |

### 2.5 `InviteService` and validation (C#)

| ID | Unit | Covers | Expected result | Automated | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| WB-C01 | `InviteService.CreateLink` | `ValidDays` null | Gateway called with 7 and a token from `InviteTokenGenerator` | – | | |
| WB-C02 | `InviteService.CreateLink` | `ValidDays` 30 | Gateway called with 30 | – | | |
| WB-C03 | `InviteService.CreateDirect` | `ValidDays` null / set; 0 / 2 created | 7 / the value; 0 / 2 responses | – | | |
| WB-C03a | `InviteService.CreateDirect` notifications | two invites to two users; the gateway throws | each user gets `UserChanged(Invites)` and one `InviteReceived` notification; nothing is sent when creation fails | – | | |
| WB-C04 | `InviteService.GetPending`, `AcceptLink`, `AcceptDirect`, `DeclineDirect` | stub returns values | Mapped responses. Exceptions passed on. | – | | |
| WB-C05 | `CreateInviteLinkRequest.Validate` | `ValidDays` null | true | `CreateInviteLink_ValidDaysIsOptional` | | |
| WB-C06 | `CreateInviteLinkRequest.Validate` | `TripId` 0; `ValidDays` 0, 1, 365, 366 | error; error, ok, ok, error | – | | |
| WB-C07 | `AcceptInviteLinkRequest.Validate` | token empty / set | false / true | – | | |
| WB-C08 | `CreateDirectInviteRequest.Validate` | usernames and emails | true | `CreateDirectInvite_AcceptsUsernamesAndEmails` | | |
| WB-C09 | `CreateDirectInviteRequest.Validate` | empty list; null list | error | `CreateDirectInvite_RequiresARecipient`, `CreateDirectInvite_RejectsNullRecipientList` | | |
| WB-C10 | `CreateDirectInviteRequest.Validate` | trip id and valid days | errors | `CreateDirectInvite_ChecksTripIdAndValidDays` | | |
| WB-C11 | `CreateDirectInviteRequest.Validate` | blank entry; `bob@`; `" bob@example.com "` (padded) | error; error; true | – | | |
| WB-C12 | `InviteTokenGenerator` | different every time; ≥ 32 bytes; link-safe | as named | `InviteTokenGeneratorTests` (3 tests) | | |
| WB-C13 | Controllers | create link / direct → 201; accept link → 200; accept direct → 200; decline → 204; invalid → 422 with the service not called | as named | – | | |

### 2.6 Coverage summary

| Unit | Covered by |
|---|---|
| `InviteServiceImpl` helpers (D1–D3) | WB-J01 – WB-J06 |
| `InviteServiceImpl` links (P1–P12) | WB-J07 – WB-J18 |
| `InviteServiceImpl` direct (P1–P13, expiry and invite rules, list loop) | WB-J19 – WB-J32, WB-J43 – WB-J50 |
| `DirectInviteDAOImpl` | WB-J33 – WB-J42, WB-J51, WB-J52 |
| `InviteService`, validation, token generator, controllers | WB-C01 – WB-C13 |

## 3. Observations

- **The error message doesn't match the rule.** The Java message says `valid_days` must be "between 1 and 365", but 0 is accepted and means 7 days. Through the API, 0 is rejected with 422 before it reaches Java, so users never see this.
- **Expiry is in UTC.** An invite closes at 00:00 UTC after the trip's last day, which is 01:00 or 02:00 in Denmark.
- **Two invites at the exact same moment can both pass.** The "already invited" check and the insert are separate steps, so two members inviting one person by username and by email at the same instant could create two invites. The pending list still shows one per trip.
- **Invites created before these rules keep their old expiry** and may still be addressed to people who are not on the platform.
