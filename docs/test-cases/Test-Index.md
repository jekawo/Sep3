# Test cases

Black-box and white-box test cases for Tagalong, one file per feature.

| Feature | Sprint | File |
|---|---|---|
| Users: register, log in, refresh, log out, change and delete account | 1 and 2 | [Users-and-login.md](Users-and-login.md) |
| Trips: create and list | 1 | [Trips.md](Trips.md) |
| Activities and votes, editing an activity | 1 and 2 | [Activities-and-votes.md](Activities-and-votes.md) |
| Invites: invite links and direct invites | 1 | [Invites.md](Invites.md) |
| Personal budget summary: budget, spent and planned | 2 | [PersonalBudgetSummary.md](PersonalBudgetSummary.md) |
| Blazor frontend: login, register, account, trips, activities, invites, budget and expenses | 1 and 2 | [Frontend.md](Frontend.md) |

## How the two kinds of test are made

- **Black-box** cases come from the requirements only, never the code. Each file lists the
  equivalence classes and boundary values first, and each case names the classes it covers.
  They run against the public API with the whole stack running (PostgreSQL, Java server,
  WebApi), for example from `C#/WebApi/WebApi.http` or `WebApi-rider.http`.
- **White-box** cases come from the code. Each method's decisions are numbered, and the cases
  together run every statement and both outcomes of every decision. They are unit tests: the
  gRPC gateways and the DAOs are replaced with stubs, except DAO cases, which need a test
  database built from `Java/TagalongJavaServer/database/schema.sql`.
- **Frontend** cases in [Frontend.md](Frontend.md) work the same way, one level up: black-box
  cases are steps a tester follows in the browser, and white-box cases are xUnit tests for
  the helpers and services and bUnit tests for the pages and components.

The columns "Actual result" and "Pass/Fail" are filled in when a case is run. The "Automated"
column names an existing xUnit test in `C#/WebApi.Tests` when one already covers the case.

## Shared conventions

**Error mapping.** Errors from the Java server reach the client as these HTTP statuses
(`GrpcStatusExtensions.ToHttpStatus`):

| gRPC status | HTTP |
|---|---|
| `INVALID_ARGUMENT` | 422 |
| `NOT_FOUND` | 404 |
| `PERMISSION_DENIED` | 403 |
| `ALREADY_EXISTS` | 409 |
| `FAILED_PRECONDITION` | 409 |
| `UNIMPLEMENTED` | 501 |
| `UNAVAILABLE` (Java server down) | 503 |
| `INTERNAL` (database error) | 500, with no details in the body |

Validation in the WebApi answers 422 before the Java server is called. A body that cannot be
read as the request type (for example `"startDate": "tomorrow"`) gets 400 from `[ApiController]`.
A route value that is not a number (for example `/api/activities/abc`) gets 404, because the
`{id:long}` route constraint does not match. `NotImplementedException` gives 501.

**Users in the test data.** Every file uses the same users. Register them first, with password
`Passw0rd!`:

| Name | Username | Email |
|---|---|---|
| Alice | `alice` | `alice@example.com` |
| Bob | `bob` | `bob@example.com` |
| Carol | `carol` | `carol@example.com` (never a member of the test trip) |

`tokenA`, `tokenB` and `tokenC` are their access tokens from `POST /api/users/login`.
