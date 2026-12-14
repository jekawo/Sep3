# Test cases: Users and login

Register, log in, refresh the login, log out, change and delete the account.

## Scope

| Layer | Unit under test | File |
|---|---|---|
| C# WebApi | `UsersController` | `C#/WebApi/Controllers/UsersController.cs` |
| C# WebApi | `UserService` | `C#/WebApi/Services/UserService.cs` |
| C# WebApi | `AuthenticationService` | `C#/WebApi/Services/AuthenticationService.cs` |
| C# WebApi | `RequestExtensions` (user, login and refresh rules) | `C#/WebApi/Extensions/RequestExtensions.cs` |
| C# WebApi | `PasswordHasher`, `RefreshTokenGenerator` | `C#/WebApi/Helpers/` |
| C# WebApi | `GrpcUserGateway.OrNull` | `C#/WebApi/Gateways/GrpcUserGateway.cs` |
| Java gRPC server | `UserServiceImpl` | `Java/TagalongJavaServer/src/main/java/tagalong/server/UserServiceImpl.java` |
| Java gRPC server | `RefreshTokenServiceImpl` | `Java/TagalongJavaServer/src/main/java/tagalong/server/RefreshTokenServiceImpl.java` |
| Java gRPC server | `UserDAOImpl.findCredentialsByLogin`, `RefreshTokenDAOImpl.markUsed` | `Java/TagalongJavaServer/src/main/java/tagalong/dao/` |

### Requirements

- U1: Anyone can register with a name, a username, an email and a password: `POST /api/users` → 201.
- U2: The username is required and cannot contain `@`. The email must look like `x@y.z`.
- U3: The password has at least 6 characters, with a lowercase letter, an uppercase letter, a digit and a symbol. `_` does not count as a symbol.
- U4: Usernames and emails are unique, ignoring case → 409.
- U5: A user logs in with their username **or** email and their password: `POST /api/users/login` → 200 with an access token (15 minutes) and a refresh token (7 days). Username and email are matched ignoring case.
- U6: An unknown user and a wrong password give the same answer: 401.
- U7: `POST /api/users/refresh` swaps a refresh token for a new login. Each refresh token works once. Using one a second time logs the user out everywhere (all their refresh tokens are removed).
- U8: `POST /api/users/logout` removes the refresh token and always answers 204.
- U9: `PUT /api/users` changes name, username, email or password and requires the current password (`previousPassword`). Fields left empty keep their value, and at least one field must change → otherwise 422. A new password logs the user out on every device. `GET /api/users/me` returns the caller's name, username and email. `DELETE /api/users` deletes the account. **Deleting is not implemented in the Java server yet and ends in 501.**
- U10: Missing fields give 422 and list every field that is wrong.

---

## 1. Black-box test cases

### 1.1 Equivalence classes

| Input | Valid classes | Invalid classes |
|---|---|---|
| Name (register) | V9: non-empty | I22: empty or spaces |
| Username (register) | V1: non-empty, no `@` | I1: empty or spaces; I2: contains `@`; I3: already used (any case) |
| Email (register) | V2: `x@y.z` shape | I4: empty; I5: no `@` or no `.` after `@`; I6: contains a space; I7: already used (any case) |
| Password (register) | V3: ≥ 6 chars with all four kinds | I8: 5 chars; I9: missing lowercase; I10: missing uppercase; I11: missing digit; I12: missing symbol; I13: only `_` as symbol |
| Login name | V4: username; V5: email; V6: either in other case | I14: unknown; I15: empty |
| Login password | V7: correct | I16: wrong; I17: empty |
| Refresh token | V8: unused and not expired | I18: unknown; I19: already used; I20: expired; I21: empty |

### 1.2 Boundary values

| Variable | Boundaries tested |
|---|---|
| Password length | 5 characters (invalid), 6 characters (valid) |
| Refresh token age | just before 7 days (valid), after 7 days (invalid) |
| Access token age | just before 15 minutes (valid), after 15 minutes (401) |
| Use of a refresh token | first use (valid), second use (invalid, logs out everywhere) |

### 1.3 Test cases

| ID | Classes | Precondition | Input | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| BB-U01 | V1 V2 V3 | `alice` not registered | `POST /api/users` `{name: "Alice Andersen", username: "alice", email: "alice@example.com", password: "Passw0rd!"}` | 201, empty body | | |
| BB-U02 | V3 boundary | – | password `Aa1!aa` (6 chars) | 201 | | |
| BB-U03 | I8 | – | password `Aa1!a` (5 chars) | 422, error on `Password` | | |
| BB-U04 | I9 | – | password `AA1!AA` | 422, `Password` | | |
| BB-U05 | I10 | – | password `aa1!aa` | 422, `Password` | | |
| BB-U06 | I11 | – | password `Aab!aa` | 422, `Password` | | |
| BB-U07 | I12 | – | password `Aa1aaa` | 422, `Password` | | |
| BB-U08 | I13 | – | password `Aa1_aa` | 422, `Password` | | |
| BB-U09 | I1 | – | username `"   "` | 422, `Username` | | |
| BB-U10 | I2 | – | username `al@ce` | 422, "User name cannot contain @." | | |
| BB-U11 | I4 I5 | – | email `""`, then `alice@example`, then `alice.example.com` | 422, `Email` each time | | |
| BB-U12 | I6 | – | email `ali ce@example.com` | 422, `Email` | | |
| BB-U13 | U10 | – | `{}` | 422 with errors on `Name`, `Username`, `Email` **and** `Password` | | |
| BB-U13a | I22 | – | name `"   "`, rest valid | 422, `Name` | | |
| BB-U14 | I3 | `alice` registered | username `ALICE`, new email | 409, "The username is already taken." | | |
| BB-U15 | I7 | `alice@example.com` registered | new username, email `Alice@Example.com` | 409, "The email is already in use." | | |
| BB-U16 | V4 V7 | `alice` registered | `POST /api/users/login` `{usernameOrEmail: "alice", password: "Passw0rd!"}` | 200 with `token`, `expiry` ≈ now + 15 min, `refreshToken`, `refreshTokenExpiry` ≈ now + 7 days | | |
| BB-U17 | V5 | – | `usernameOrEmail: "alice@example.com"` | 200 | | |
| BB-U18 | V6 | – | `usernameOrEmail: "ALICE"`, then `"ALICE@EXAMPLE.COM"` | 200 both times | | |
| BB-U19 | V4 I16 | – | correct username, password `passw0rd!` | 401 | | |
| BB-U20 | I14 | – | `usernameOrEmail: "nobody"` | 401, the same answer as BB-U19 | | |
| BB-U21 | I15 I17 | – | `{usernameOrEmail: "", password: ""}` | 422 on both fields | | |
| BB-U22 | U5 | logged in as Alice | `GET /api/trips` with `tokenA` | 200. The token works on protected endpoints. | | |
| BB-U23 | access token boundary | `tokenA` older than 15 minutes | `GET /api/trips` | 401 | | |
| BB-U24 | V8 | refresh token R from a login | `POST /api/users/refresh` `{refreshToken: R}` | 200 with a new token and a **different** refresh token R2 | | |
| BB-U25 | I19 | R was used in BB-U24 | refresh with R again | 401. Afterwards R2 also gives 401 (all of Alice's refresh tokens are removed). | | |
| BB-U26 | I18 | – | refresh with `"not-a-token"` | 401 | | |
| BB-U27 | I20 | a refresh token older than 7 days (set `expires_at` in the database) | refresh with it | 401 | | |
| BB-U28 | I21 | – | refresh with `""` | 422 | | |
| BB-U29 | U8 | refresh token R from a login | `POST /api/users/logout` `{refreshToken: R}`, then refresh with R | 204, then 401 | | |
| BB-U30 | U8 | – | logout with `"unknown"` | 204 | | |
| BB-U31 | U7 U8 | R was already used | logout with R | 204. Every refresh token for the user is removed. | | |
| BB-U32 | U9 | logged in | `PUT /api/users` `{previousPassword: "wrong", password: "N3w!pass"}` | 403 | | |
| BB-U33 | U9 | logged in, `bob` exists | `PUT /api/users` `{previousPassword: "Passw0rd!", username: "bob"}` | 409, "The username is already taken." | | |
| BB-U34 | U9 | logged in | `PUT /api/users` `{previousPassword: "Passw0rd!", username: "alice2"}` | 204. `GET /api/users/me` shows username `alice2`, the name and email unchanged. Login works with `alice2`. | | |
| BB-U34a | U9 | logged in | `PUT /api/users` `{previousPassword: "Passw0rd!", name: "Alice B. Andersen"}` | 204. `GET /api/users/me` shows the new name. | | |
| BB-U34b | U9 | logged in, refresh token R | `PUT /api/users` `{previousPassword: "Passw0rd!", password: "N3w!pass"}` | 204. Login works with `N3w!pass`, not with `Passw0rd!`. Refreshing with R gives 401. | | |
| BB-U34c | U9 | logged in | `PUT /api/users` `{previousPassword: "Passw0rd!"}` (nothing to change) | 422, "Send at least one of name, username, email or password." | | |
| BB-U34d | U9 | logged in | `PUT /api/users` `{previousPassword: "Passw0rd!", username: "ALICE"}` (own username, other case) | 204 (not a conflict with yourself) | | |
| BB-U34e | U9 | logged in | `GET /api/users/me` | 200 with `name`, `username` and `email` of the caller | | |
| BB-U35 | U9 | logged in | `PUT /api/users` `{}` | 422, `PreviousPassword` | | |
| BB-U36 | U9 | logged in | `DELETE /api/users` | 501 (not implemented in the Java server) | | |
| BB-U37 | – | no token | `PUT /api/users`, `DELETE /api/users`, `GET /api/users/me`, `GET /api/users/invites/pending` | 401 each | | |

---

## 2. White-box test cases

### 2.1 `AuthenticationService.Refresh` (C#)

```
 1  hash = Hash(refreshToken); stored = refreshTokens.GetByHash(hash)
 D1 stored is null                        ── true ──> return null                                [P1]
 D2 stored.Used                           ── true ──> DeleteAllForUser; return null              [P2]
 D3 stored.ExpiresAt <= UtcNow            ── true ──> return null                                [P3]
 D4 !TryMarkAsUsed(hash)                  ── true ──> DeleteAllForUser; return null              [P4]
 5  user = users.GetById(stored.UserId)
 D5 user is null                          ── true ──> return null                                [P5]
                                          ── false ─> return CreateLogin(user)                   [P6]
```

Stubs: `IRefreshTokenGateway` and `IUserGateway` that return set values and record calls.

| ID | Path | Stub setup | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-A01 | P1 | `GetByHash` returns null | `null`. `DeleteAllForUser` and `TryMarkAsUsed` not called. | | |
| WB-A02 | P2 | `Used = true`, user 4 | `null`. `DeleteAllForUser(4)` called once. `TryMarkAsUsed` not called. | | |
| WB-A03 | P3 (boundary) | `Used = false`, `ExpiresAt = UtcNow` (or 1 s ago) | `null`. Nothing deleted. | | |
| WB-A04 | P4 | not used, not expired, `TryMarkAsUsed` returns false | `null`. `DeleteAllForUser` called once. | | |
| WB-A05 | P5 | all checks pass, `GetById` returns null | `null` | | |
| WB-A06 | P6 | all checks pass, user found | A `LoginResponse`. `TryMarkAsUsed` called with the hash, not the raw token. A new refresh token is stored with `ExpiresAt` 7 days ahead. | | |

### 2.2 `AuthenticationService.Logout` and `CreateLogin` (C#)

| ID | Path | Stub setup | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-A07 | `stored is null` | `GetByHash` returns null | Returns. No delete calls. | | |
| WB-A08 | `stored.Used` | used token for user 4 | `DeleteAllForUser(4)`. `Delete` not called. | | |
| WB-A09 | not used | unused token | `Delete(hash)` once. `DeleteAllForUser` not called. | | |
| WB-A10 | `CreateLogin` | user 9 `"alice"`, test JWT key of 32+ bytes | Token valid for 15 minutes with claims `Name = alice` and `NameIdentifier = 9`. Stored refresh hash equals `RefreshTokenGenerator.Hash(response.RefreshToken)`. | | |

### 2.3 `UserService` (C#)

`Create`:

```
 D1 GetByLogin(username) is not null  ── true ──> Conflict(UsernameTaken)   [P1]
 D2 GetByLogin(email) is not null     ── true ──> Conflict(EmailTaken)      [P2]
 3  hash password; users.Create(...); Success                               [P3]
```

`Update`:

```
 1  blank fields become null (unchanged), the others are trimmed (not the password)
 D0 every field null                               ── true ──> Invalid(NothingToUpdate)   [P0]
 D1 user is null                                   ── true ──> NotFound           [P1]
 D2 !VerifyPassword(previous)                      ── true ──> Forbidden          [P2]
 D3 username given  ─ D4 owned by another user ── true ──> Conflict(Username)  [P3]
 D5 email given     ─ D6 owned by another user ── true ──> Conflict(Email)     [P4]
 D7 password given  ── true ──> new salt and hash
 D9 !users.Update(UserUpdate(...))                 ── true ──> throw InvalidOperationException  [P7]
 D8 password given  ── true ──> DeleteAllForUser                               [P5 / P6]
```

| ID | Method / path | Stub setup | Input | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| WB-S01 | Create P1 | `GetByLogin("alice")` returns a user | alice / alice@x.dk | `Conflict`, "The username is already taken." `users.Create` not called. | | |
| WB-S02 | Create P2 | username free, email found | | `Conflict`, "The email is already in use." | | |
| WB-S03 | Create P3 | both free | password `Passw0rd!` | `Success`. `Create` called with a Base64 salt and hash that `PasswordHasher.Verify` accepts for `Passw0rd!`. | | |
| WB-S03a | Update P0 | – | only previous password; or every field `"  "` | `Invalid` "Send at least one of name, username, email or password." `GetById` not called. | | |
| WB-S04 | Update P1 | `GetById` null | username `x` | `NotFound` | | |
| WB-S05 | Update P2 | user found | wrong previous password | `Forbidden`. `users.Update` not called. | | |
| WB-S06 | Update P3 (D4 true) | `GetByLogin("bob")` returns user 2, caller 1 | username `bob` | `Conflict(UsernameTaken)` | | |
| WB-S07 | Update D4 false (same user) | `GetByLogin("alice")` returns user 1, caller 1 | username `alice` | Continues, `Success` | | |
| WB-S08 | Update P4 (D6 true) | email owned by user 2 | email `bob@x.dk` | `Conflict(EmailTaken)` | | |
| WB-S09 | Update D3, D5, D7 false | `Update` returns true | only name `" Alice "` | `Success`. `Update` gets `UserUpdate(1, null, null, "Alice", null, null)`. `DeleteAllForUser` **not** called. | | |
| WB-S10 | Update D7 and D8 true | | new password | New salt and hash differ from the old ones. `DeleteAllForUser(1)` called after `Update`. | | |
| WB-S11 | Update, whitespace fields | | username `"  "`, email `"  "`, name `"Bo"` | Username and email treated as not given, no lookups | | |
| WB-S11a | Update P7 | `Update` returns false | name `"Bo"` | `InvalidOperationException`. `DeleteAllForUser` not called. | | |
| WB-S12 | Delete, not found | `GetById` null | | `NotFound`. `users.Delete` not called. | | |
| WB-S13 | Delete, found | user found | | `users.Delete` then `DeleteAllForUser`, in that order. `Success`. | | |
| WB-S14 | Login, not found | `GetByLogin` null | | `null` | | |
| WB-S15 | Login, wrong password | user found | wrong password | `null` | | |
| WB-S16 | Login, correct | user found | correct password | The user | | |

### 2.4 `UsersController` (C#)

| ID | Covers | Setup | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-UC01 | `CreateUser` invalid | invalid request | `UnprocessableEntityObjectResult`. Service not called. | | |
| WB-UC02 | `CreateUser` success / failure | service returns `Success`, then `Conflict` | `CreatedResult`, then `ObjectResult` with status 409 | | |
| WB-UC03 | `Login` user null | `LoginByUsernameOrEmail` returns null | `UnauthorizedResult`. `CreateLogin` not called. | | |
| WB-UC04 | `Login` success | returns a user | `OkObjectResult` with the `LoginResponse` | | |
| WB-UC05 | `Refresh` null / not null | `Refresh` returns null, then a login | `Unauthorized`, then `Ok` | | |
| WB-UC06 | `Logout` | any | `NoContentResult` | | |

### 2.5 Validation, hashing and gateway (C#)

| ID | Unit | Covers | Expected result | Automated | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| WB-V01 | `CreateUserRequest.Validate` | valid | true | `CreateUser_AcceptsValidRequest` | | |
| WB-V01a | `CreateUserRequest.Validate` | name empty or spaces | error on `Name` | – | | |
| WB-V02 | `CreateUserRequest.Validate` | every field missing | four errors (name, username, email, password) | `CreateUser_ReportsEveryMissingField` | | |
| WB-V03 | `CreateUserRequest.Validate` | `@` in username | error on `Username` | `CreateUser_RejectsAtSignInUsername` | | |
| WB-V04 | `CreateUserRequest.Validate` | password regex: 5 chars, each missing kind, `_` as symbol | error on `Password` each time | – | | |
| WB-V05 | `UpdateUserRequest.Validate` | previous password missing; weak new password; invalid new email; `@` in new username | one error each | `UpdateUser_*` (4 tests) | | |
| WB-V06 | `UpdateUserRequest.Validate` | only previous password | true (empty fields are not checked) | – | | |
| WB-V07 | `LoginRequest.Validate` | both missing | two errors | `Login_RequiresUsernameOrEmailAndPassword` | | |
| WB-V08 | `RefreshTokenRequest.Validate` | token / empty | true / false | `RefreshToken_AcceptsToken` (valid only) | | |
| WB-V09 | `PasswordHasher` | verify correct password; new salt each time | true; different salts | `Verify_AcceptsTheHashedPassword`, `Hash_UsesANewSaltEveryTime` | | |
| WB-V10 | `PasswordHasher.Verify` | wrong password | false | – | | |
| WB-V11 | `RefreshTokenGenerator` | different tokens; same hash for same token; hash differs and hides the token | as named | `RefreshTokenGeneratorTests` (5 tests) | | |
| WB-V12 | `GrpcUserGateway.OrNull` | call throws `RpcException(NotFound)` | `null` | – | | |
| WB-V13 | `GrpcUserGateway.OrNull` | call throws `RpcException(Unavailable)` | Exception is passed on (the `when` filter does not catch it) | – | | |

### 2.6 `UserServiceImpl` (Java)

`createUser`:

```
 D1 email, username, hash or salt blank   ── true ──> INVALID_ARGUMENT   [P1]
 D2 username contains "@"                 ── true ──> INVALID_ARGUMENT   [P2]
 3  userDAO.create(email.trim().toLowerCase(), username.trim(), ...)
      └─ SQLException 23505 (D3 true)    ──> ALREADY_EXISTS            [P3]
      └─ other SQLException (D3 false)   ──> INTERNAL                  [P4]
 4  onNext(user)                                                       [P5]
```

| ID | Method / path | Input / stub | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-J01 | createUser P1 | each of the four fields blank in turn | `INVALID_ARGUMENT`. DAO not called. | | |
| WB-J02 | createUser P2 | username `a@b` | `INVALID_ARGUMENT`, "Brugernavnet må ikke indeholde @" | | |
| WB-J03 | createUser P3 | DAO throws `SQLException` with state `23505` | `ALREADY_EXISTS` | | |
| WB-J04 | createUser P4 | DAO throws state `08006` | `INTERNAL`, "Databasefejl" | | |
| WB-J05 | createUser P5 | email `" Alice@Example.COM "`, username `" alice "` | DAO called with `alice@example.com` and `alice`. `onNext` then `onCompleted`. | | |
| WB-J06 | getUserById | DAO returns user / empty / throws | `onNext` / `NOT_FOUND` / `INTERNAL` | | |
| WB-J07 | getCredentialsById | DAO returns credentials / empty / throws | `onNext` / `NOT_FOUND` / `INTERNAL` | | |
| WB-J08 | getCredentialsByLogin | input `"  alice "` | DAO called with `"alice"` (trimmed) | | |

### 2.7 `RefreshTokenServiceImpl` (Java)

| ID | Method / path | Input / stub | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-J09 | createRefreshToken, blank hash | `token_hash = ""` | `INVALID_ARGUMENT`. DAO not called. | | |
| WB-J10 | createRefreshToken, no expiry | hash set, `expires_at` not set | `INVALID_ARGUMENT` | | |
| WB-J11 | createRefreshToken, success | valid | DAO called with the same instant (seconds and nanos). `Empty` returned. | | |
| WB-J12 | createRefreshToken, 23503 | DAO throws `23503` (user does not exist) | `NOT_FOUND`, "Bruger findes ikke" | | |
| WB-J13 | createRefreshToken, other SQL error | DAO throws another state | `INTERNAL` | | |
| WB-J14 | getRefreshToken | found / empty / throws | `onNext` / `NOT_FOUND` "Token findes ikke" / `INTERNAL` | | |
| WB-J15 | markRefreshTokenUsed | DAO returns true / false / throws | `marked = true` / `marked = false` / `INTERNAL` | | |
| WB-J16 | deleteRefreshToken, deleteRefreshTokensForUser | DAO succeeds / throws | `Empty` / `INTERNAL` | | |

### 2.8 DAOs (Java, test database)

| ID | Unit | Database setup | Call | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| WB-J17 | `UserDAOImpl.findCredentialsByLogin` | user `alice` / `alice@example.com` | `"ALICE"`, `"Alice@Example.com"`, `"nobody"` | Found, found, empty | | |
| WB-J18 | `RefreshTokenDAOImpl.markUsed` | unused token H | `markUsed(H)` twice | `true`, then `false` (the row is only changed while `used = FALSE`) | | |
| WB-J19 | `RefreshTokenDAOImpl.markUsed` | – | `markUsed("unknown")` | `false` | | |
| WB-J20 | `RefreshTokenDAOImpl.findByHash` | token with `used = true` | `findByHash` | `used` is true and `expires_at` matches to the microsecond | | |

### 2.9 Coverage summary

| Unit | Covered by |
|---|---|
| `AuthenticationService` (Refresh D1–D5, Logout, CreateLogin) | WB-A01 – WB-A10 |
| `UserService` (Create, Update D1–D8, Delete, Login) | WB-S01 – WB-S16 |
| `UsersController` (user and login actions) | WB-UC01 – WB-UC06 |
| Validation, hashing, `OrNull` | WB-V01 – WB-V13 |
| `UserServiceImpl`, `RefreshTokenServiceImpl` | WB-J01 – WB-J16 |
| DAOs | WB-J17 – WB-J20 |

## 3. Observations

- **Deleting the account gives 501.** `GrpcUserGateway.Delete` throws `NotImplementedException`, because the Java server has no call for it. BB-U36 documents today's behaviour and should change to 204 when it is built. Changing the account works (BB-U34 – BB-U34e).
- **The "nothing to change" check comes before the password check.** `PUT /api/users` with a wrong password and no changes gives 422, not 403, so it does not tell you whether the password was right. That is fine, but worth knowing when reading BB-U34c.
- **Email case is handled in two places.** Java lowercases the email when it stores it, and both duplicate checks compare ignoring case, so `Alice@Example.com` is caught (BB-U15). Keep both if either side changes.
