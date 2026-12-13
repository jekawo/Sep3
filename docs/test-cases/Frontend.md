# Test cases: Blazor frontend

The pages and components in `C#/Tagalong/Tagalong.Client` for the features covered so far:
login and register, your account, trips, activities and votes, invites and the personal budget
with its expenses. The expense forms themselves (`AddExpense`, `EditExpense`) and the emergency
contacts page are not included yet.

## Scope

| Area | Units under test | Files |
|---|---|---|
| Login and register | `Login.razor`, `Register.razor`, `Routes.razor` (session start), `LoginFormModel`, `RegisterFormModel`, `HttpAuthService`, `TokenStore`, `CustomAuthStateProvider`, `CurrentUser`, `JwtHelper` | `Components/Pages/`, `Models/`, `Services/`, `Helpers/` |
| Account | `Account.razor` (details, log out) | `Components/Pages/` |
| Calling the API | `AuthorizationHelper.SendAuthorizedAsync` / `AddBearerToken`, the `Http*Service` classes | `Helpers/AuthorizationHelper.cs`, `Services/` |
| Trips | `MyTrips.razor`, `CreateTrip.razor`, `EditTrip.razor`, `TripCard`, `TripSwitcher`, `SelectedTripState`, `TripFormatting`, `Stamp.LabelFor` / `ColorFor` | |
| Activities | `Activities.razor`, `AddActivity.razor`, `EditActivity.razor`, `ActivityCard`, `VoteButton`, `ActivityFormatting` | |
| Invites | `MyTrips.razor` (pending invites), `InviteCard`, `InvitePeople.razor`, `InviteLanding.razor`, `AcceptInvite.razor` | |
| Budget | `Budget.razor`, `PersonalBudget`, `BudgetFormModel`, `HttpBudgetService`, `ExpenseBalances`, `ExpenseRow`, `ParticipantBalanceRow`, `BalanceExpenseLine`, `HttpExpenseService.GetExpensesAsync` | |
| Navigation | `Sidebar`, `BottomNav`, `NavSections.Get` | `Components/Layout/` |

### How these are run

- **Black-box** cases are manual UI tests in a browser, with the whole stack running
  (PostgreSQL, Java server, WebApi, Blazor app) and the users from [Test-Index.md](Test-Index.md)
  registered. Each case lists the steps a tester follows and what they should see. They can later
  be automated with Playwright.
- **White-box** cases are unit tests. Plain classes (helpers, `SelectedTripState`, form models,
  services) use xUnit. Services get an `HttpClient` with a fake `HttpMessageHandler` that returns
  set responses. Pages and components use **bUnit**, which renders a component in memory and lets
  the test click buttons and read the markup, with the services replaced by fakes. Neither has a
  test project yet: they need a `Tagalong.Client.Tests` project with xUnit and bUnit.

### Requirements

- F1: Register with name, username, email, password and repeated password. On success, go to the login page.
- F2: Log in with username or email and password. On success, go to My trips, or back to the invite link you came from. The login lasts while the browser tab is open (also after a reload) and is refreshed by itself when the access token runs out.
- F3: My trips shows your active trips, sorted by start date with trips without dates last, and your pending invites.
- F4: The soonest trip is used automatically ("Next up"). You can select another trip ("✓ Selected") and unselect it again. The selected trip opens when you use Activities and Budget in the menu.
- F5: Create a trip with a name and optional destination, dates and group budget. Edit a trip's details.
- F6: Activities shows a trip's activities, most votes first, then by date and time. Activities whose times overlap on the same day are marked "Time overlap". You can vote and remove your vote.
- F7: Add an activity with a name and optional description, date, times, location, price and category.
- F8: Decline a pending invite from My trips. View, accept or decline a single invite. Invite people by username, email or link. Only people on the platform can be invited by name, each only once, and the page says why an invite was refused. Open an invite link: join directly when logged in, or log in or register first and then come back to the link.
- F9: Budget shows your personal budget for a trip, what you have spent (your share of the trip's expenses), what you plan to spend (activities you voted for) and what is left. You can add, change and remove your budget. A budget of 0 is a budget. Amounts use Danish formatting (`3.000 kr`).
- F11: Budget also lists your personal payments (expenses you paid only for yourself) and, for each other person on the trip, what you owe each other and the expenses behind it. You can add an expense, and edit the ones you added or paid.
- F12: The Account page shows your name, username and email. You can change them after confirming your password, and log out.
- F13: The person who suggested an activity can edit it.
- F10: Every error shows a message instead of breaking the page.

---

## 1. Black-box test cases

### 1.1 Equivalence classes for the forms

| Form / field | Valid classes | Invalid classes |
|---|---|---|
| Register: name | non-empty | empty |
| Register: username | non-empty, no `@` | empty; contains `@` (server rejects); taken |
| Register: email | `x@y.z` | empty; no `@`; `x@y` without a dot (passes the page, the server rejects it) |
| Register: password | ≥ 6 chars with lowercase, uppercase, digit, symbol | 5 chars; one kind missing; `_` as the only symbol |
| Register: repeat password | same as password | different |
| Login | username or email (any case) + correct password | empty field; unknown user; wrong password |
| Create trip: name | non-empty | empty or spaces |
| Create trip: dates | none; one; end ≥ start | end before start (only the server checks this) |
| Create trip / budget amount | empty; 0; positive | negative |
| Add activity: name | non-empty | empty |
| Add activity: times | none; one; end ≥ start | end before start (only the server checks this) |
| Add activity: price | empty; 0; positive | negative |
| Budget form: amount | 0 to 100.000.000 | empty; negative; over 100.000.000 |
| Edit activity: link | empty; `http://…` or `https://…` with a host | `ftp://…`; no scheme; `https://` without a host |
| Account: changes | at least one of name, username, email changed | nothing changed; username or email taken; wrong password |

### 1.2 Register and login

| ID | Precondition | Steps | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| BB-F01 | `dave` not registered | Open `/register`. Enter `Dave Dahl`, `dave`, `dave@example.com`, `Passw0rd!` twice. Click **Create account**. | The button shows "Creating account..." and is disabled while waiting. Then the login page opens. | | |
| BB-F02 | – | On `/register`, click **Create account** with every field empty | "Name is required.", "Username is required.", "Email is required.", "Password is required.", "Please repeat your password." under the fields. No request is sent. | | |
| BB-F03 | – | Password `Aa1!a` (5 characters) | "Password must be at least 6 characters." | | |
| BB-F04 | – | Passwords `aa1!aa`, `AA1!AA`, `Aab!aa`, `Aa1aaa`, `Aa1_aa` in turn | "Password must contain uppercase, lowercase, a number and a symbol." each time | | |
| BB-F05 | – | Password `Aa1!aa`, repeat `Aa1!ab` | "Passwords do not match." | | |
| BB-F06 | – | Email `dave.example.com` | "Enter a valid email address." | | |
| BB-F07 | – | Email `dave@example` (no dot), rest valid | The page sends it. The server rejects it, and the page shows "Please check your registration details." | | |
| BB-F08 | – | Username `da@ve`, rest valid | "Please check your registration details." (only the server checks for `@`) | | |
| BB-F09 | `alice` registered | Register with username `alice` | "That username or email is already in use." The page stays open. | | |
| BB-F10 | WebApi stopped | Register with valid data | "Unable to create account. Please try again." | | |
| BB-F11 | – | On `/register`, click **Already have an account? Log in** | The login page opens | | |
| BB-F12 | `alice` registered | Open `/login`. Enter `alice` / `Passw0rd!`. Click **Log in**. | The button shows "Logging in..." while waiting, then My trips opens | | |
| BB-F13 | – | Log in with `ALICE@EXAMPLE.COM` / `Passw0rd!` | My trips opens (email and any case work, although the field says "Username") | | |
| BB-F14 | – | Log in with `alice` / `wrong` | "Incorrect username or password." The password field keeps its value. | | |
| BB-F15 | – | Log in with `nobody` / `Passw0rd!` | "Incorrect username or password." (the same message as BB-F14) | | |
| BB-F16 | – | Click **Log in** with both fields empty | "Username is required." and "Password is required." No request is sent. | | |
| BB-F17 | WebApi stopped | Log in | "Unable to log in. Please try again." | | |
| BB-F18 | – | On `/login`, click **Create account** | The register page opens | | |
| BB-F19 | Logged in | Reload the page (F5) | Still logged in (the tokens are kept in the tab's `sessionStorage`) | | |
| BB-F19a | Logged in | Open the app in a **new** tab | Not logged in (`sessionStorage` belongs to one tab) | | |
| BB-F20 | Logged in for more than 15 minutes | Open My trips | The trips load. The app swapped the refresh token for a new login by itself. | | |
| BB-F20a | Logged in, then the refresh token is removed in the database | Wait 15 minutes and open My trips | Logged out: the stored login is cleared and the page shows its load error | | |
| BB-F21 | Not logged in | Open `/trips` directly | Expected: sent to the login page. **Today: "We couldn't load your trips…"**, because the pages don't require a login. | | |
| BB-F21a | Account page | Open **Account** | Name, username and email are shown | | |
| BB-F21b | Same | Change the name, click save, enter the password, confirm | "Your details are saved." The new name is shown. | | |
| BB-F21c | Same | Click save without changing anything | "There are no changes to save." No password is asked for. | | |
| BB-F21d | Same | Change the name, confirm with a wrong password | "That password is wrong." The dialog stays open. | | |
| BB-F21e | Same | Change the username to `bob` (taken), confirm | "That username or email is already in use." | | |
| BB-F21f | Same | Click **Log out** | The login page opens. Going back to `/trips` shows the load error, and the refresh token no longer works. | | |
| BB-F21g | Not logged in | Open `/account` | "Log in to see your account." | | |

### 1.3 Trips

| ID | Precondition | Steps | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| BB-F22 | Logged in, no trips | Open My trips | "You don't have any trips yet." with **Plan your first trip** | | |
| BB-F23 | – | Click **+ New trip**. Enter only "Berlin". Click **Create trip**. | My trips opens and shows "Berlin" | | |
| BB-F24 | – | Create a trip named "Rome", destination "Roma, Italy", 2027-05-01 to 2027-05-07, budget 3000 | The card shows the stamp "ROMA" and "Roma, Italy · 1 – 7 May 2027" | | |
| BB-F25 | – | Create a trip with dates 2027-06-28 to 2027-07-04 | The card shows "28 Jun – 4 Jul 2027" | | |
| BB-F26 | – | Click **Create trip** with an empty name, then with only spaces | A required-field error under the name. No request is sent. | | |
| BB-F27 | – | Budget `-1` | "Budget cannot be negative." | | |
| BB-F28 | – | Start 2027-05-02, end 2027-05-01 | Expected: an error under the end date. **Today: "We couldn't create your trip. Try again."** (only the server checks the order). | | |
| BB-F29 | Trips starting 2027-06-01, 2027-05-01 and one without dates | Open My trips | Order: 2027-05-01, 2027-06-01, no dates. The first shows **Next up**. | | |
| BB-F30 | Same | Click **○ Select** on the 2027-06-01 trip | It moves to the top and shows **✓ Selected**. No trip shows Next up. | | |
| BB-F31 | Same | Click **✓ Selected** | Order and Next up return to BB-F29 | | |
| BB-F32 | Trip ended yesterday | Open My trips | The trip is not shown (only active trips are listed) | | |
| BB-F33 | WebApi stopped | Open My trips | "We couldn't load your trips. Check your connection and try again." with **Try again**. Start the WebApi and click **Try again**: the trips load. | | |
| BB-F34 | Trip "Rome" | Click **Edit** on Rome | The form opens with Rome's name, destination, dates and budget filled in | | |
| BB-F35 | Same | Change the name and click save | Expected: My trips shows the new name. **Today: "We couldn't update your trip. Try again."** (the WebApi has no endpoint for updating a trip). | | |
| BB-F36 | – | Open `/trips/999999/edit` | "Trip not found." | | |

### 1.4 Activities and votes

Precondition for all: Alice and Bob are members of trip "Rome", which Alice has selected.

| ID | Precondition | Steps | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| BB-F37 | Rome has no activities | Click **Activities** in the menu | Opens `/trips/{rome}/activities`. "No activities yet. Suggest the first one…" with **+ Add activity**. | | |
| BB-F38 | No trips at all | Click **Activities** | "You don't have any trips yet. Create a trip first…" | | |
| BB-F39 | – | Click **+ Add activity**. Enter "Museum". Click save. | The activity list opens and shows Museum: "Suggested by you", "No votes yet", **Vote 0** | | |
| BB-F40 | – | Add "Dinner" on 2027-05-02, 19:00–21:30, location "Trastevere", price 250, category Food | The card shows "Sun 2 May · 19:00 – 21:30" | | |
| BB-F41 | – | On Add activity, click **Food**, then **Food** again | The category is selected, then unselected | | |
| BB-F42 | – | Save with an empty name | "Activity name is required". No request is sent. | | |
| BB-F43 | – | Price `-1` | "Price cannot be negative." | | |
| BB-F44 | – | Start 10:00, end 09:00 | Expected: an error under the end time. **Today: "We couldn't create your activity. Try again."** (only the server checks the order). | | |
| BB-F45 | Museum, no votes | Click **Vote** on Museum | The button turns into **Voted 1** and is disabled while saving. The label says "You voted", with your avatar. | | |
| BB-F46 | Alice voted on Museum | Log in as Bob, open Rome's activities | Museum shows "1 voted" and **Vote 1**. Suggested by alice. | | |
| BB-F47 | Same | Bob clicks **Vote** | "You + 1 voted", **Voted 2**. Bob's avatar is first. | | |
| BB-F48 | Bob voted | Bob clicks **Voted** | Back to "1 voted", **Vote 1** | | |
| BB-F49 | Museum has 2 votes, Dinner 0, "Picnic" 0 on 2027-05-01 | Reload the activities page | Order: Museum, Picnic (earlier date), Dinner | | |
| BB-F50 | – | Vote on the last activity in the list so it has the most votes | The card does **not** move until the page is loaded again | | |
| BB-F51 | Two activities on 2027-05-02: 10:00–12:00 and 11:00–13:00 | Open the list | Both show **Time overlap** | | |
| BB-F52 | 10:00–11:00 and 11:00–12:00 on the same day | Open the list | No overlap badge (touching is not overlapping) | | |
| BB-F53 | 10:00 (no end) and 10:30–11:00 | Open the list | Both show **Time overlap** (no end time counts as 1 hour) | | |
| BB-F54 | Same times on different dates; or one without a date | Open the list | No overlap badge | | |
| BB-F55 | Alice is in Rome and Berlin | On Activities, click **Change ▾**, choose Berlin | The page shows Berlin's activities, and the menu's **Activities** now opens Berlin | | |
| BB-F56 | – | Open `/trips/999999/activities` | "We couldn't find this trip." with **Back to My trips** | | |
| BB-F57 | WebApi stopped after the list loaded | Click **Vote** | "Your vote wasn't saved. Try again." with **Try again** | | |
| BB-F57a | Alice suggested Museum, Bob suggested Dinner | Alice opens the list | **Edit** on Museum only | | |
| BB-F57b | Same | Alice clicks **Edit** on Museum, changes the title and price, saves | The list opens with the new title. The details are changed. | | |
| BB-F57c | Same | On the edit page, link `example.com`, save | "Please enter a valid link starting with http:// or https://." No request is sent. | | |
| BB-F57d | Same | On the edit page, start 10:00 and end 09:00, save | "End time cannot be before start time." No request is sent. | | |
| BB-F57e | Same | Bob opens `/trips/{rome}/activities/{museum}/edit` and saves | "Only the creator can edit this activity." | | |
| BB-F57f | Museum is on Rome | Open the edit page with Berlin's trip id in the URL | "This activity does not belong to this trip." | | |

### 1.5 Invites

| ID | Precondition | Steps | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| BB-F58 | Alice invited Bob to Rome (through the API) | Bob opens My trips | "Pending invites (1)" with a card: Rome, "alice invited you", destination and dates | | |
| BB-F59 | Same | Bob clicks **Decline** | The card disappears. Reloading shows no pending invites. | | |
| BB-F60 | Bob has no invites | Open My trips | No "Pending invites" section | | |
| BB-F61 | Bob invited to Rome | Click **View invite** | The invite page shows Rome and Alice as the inviter | | |
| BB-F62 | Same | On the invite page, click **Accept invite** | My trips opens with Rome in the list and the invite gone | | |
| BB-F63 | Same | On the invite page, click **Decline** | My trips opens without the invite | | |
| BB-F63a | The invite was declined | Open `/invites/{id}` again | "This invitation is no longer available." | | |
| BB-F64 | Alice in Rome | On the Rome card, click **Invite**. Enter `bob` and send. | "Invitation sent." Bob gets a pending invite. | | |
| BB-F64a | Same | Send `bob@` | "Please enter a valid email or username." | | |
| BB-F64b | Same | Click send with an empty field | Nothing is sent | | |
| BB-F64c | Carol not invited | Send `carol@example.com` | "Invitation sent." (email works like username) | | |
| BB-F64d | Same | Send `nobody123` | "Person not found: nobody123" | | |
| BB-F64e | Bob has an open invite | Send `bob`, then `bob@example.com` | "bob has already been invited", then "bob@example.com has already been invited" | | |
| BB-F64f | Bob is on Rome | Send `bob`; then send your own username | "bob is already on the trip"; "alice is already on the trip" | | |
| BB-F64g | A trip that has ended | Send `bob` | "The trip has ended, so nobody can be invited to it" | | |
| BB-F65 | Same | Create an invite link, then copy it | A link `…/invite/{token}` with its expiry. Copying puts it on the clipboard. | | |
| BB-F66 | Not logged in | Open `/invite/{token}` and join | The login page opens. After logging in, the invite link opens again, and joining opens My trips with the trip. | | |
| BB-F66a | Not registered | Open `/invite/{token}`, go to register, register | The login page opens with the invite kept, then as BB-F66 | | |
| BB-F66b | Logged in, not a member | Open `/invite/{token}` and join | My trips opens with the trip | | |
| BB-F66c | Logged in | Open `/invite/unknown` and join | "This invitation link is invalid or has expired." | | |
| BB-F66d | Logged in, the link expired (set `expires_at` in the database) | Open it and join | "This invitation link is invalid or has expired." | | |
| BB-F66e | Logged in, the page left open for more than 15 minutes | Follow an invite link inside the app | **Join trip** is shown (the login is renewed). You are not asked to log in again. | | |

### 1.6 Budget

Precondition: Alice is in Rome and has upvoted activities totalling 480 kr. Unless a case says so, there are no expenses.

| ID | Precondition | Steps | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| BB-F67 | No budget | Click **Budget** in the menu | Opens `/trips/{rome}/budget`. Shows **+ Add your budget**. | | |
| BB-F68 | Same | Click **+ Add your budget** | A dialog "Add your budget" with an empty amount and **Save** and **Cancel**. No **Remove budget**. | | |
| BB-F69 | Same | Enter `3000`, click **Save** | The dialog closes. The card shows "480 / 3.000 kr", "Spent 0 kr", "Planned 480 kr", "Left 2.520 kr" and the note "Planned = prices of activities you voted for." | | |
| BB-F70 | Budget 3000 | Click **Change budget** | The dialog "Change your budget" shows `3000` and also **Remove budget** | | |
| BB-F71 | Same | Change it to `0`, save | "480 / 0 kr", "Left -480 kr", the bar is full and red, the note says joining all of them takes you over budget | | |
| BB-F72 | Budget 0 | Reload | Still shows the 0 budget, **not** "+ Add your budget" (0 is a budget) | | |
| BB-F73 | Budget 480 | Look at the card | "Left 0 kr", not over budget | | |
| BB-F74 | Budget set | Click **Change budget**, then **Remove budget** | Back to **+ Add your budget** | | |
| BB-F75 | – | In the dialog, clear the amount and save | "Enter an amount." No request is sent. | | |
| BB-F76 | – | Amount `-1` | "The budget cannot be negative." | | |
| BB-F77 | – | Amount `100000001` | An error is shown and no request is sent. (The message says "cannot be negative"; see observations.) | | |
| BB-F78 | – | Open the dialog, change the amount, click **Cancel** | The dialog closes. Nothing is saved. | | |
| BB-F79 | Budget 12345 | Look at the card | "12.345 kr" (Danish thousands separator) | | |
| BB-F80 | WebApi stopped while the dialog is open | Click **Save** | "We couldn't save your budget. Try again." The dialog stays open. | | |
| BB-F81 | No trips | Click **Budget** | "You don't have any trips yet. Create a trip first – then you can set a budget for it." | | |
| BB-F82 | – | Open `/trips/999999/budget` | "We couldn't find this trip." | | |

### 1.6b Budget: expenses

Precondition: Alice, Bob, Carol and Dave (`dave`, see BB-F01) are in Rome. Alice's budget is 3000 and she has upvoted
activities for 480 kr. Expenses (added by whoever paid):

| Expense | Paid by | Split between | Amount |
|---|---|---|---|
| Museum ticket | Alice | Alice | 140 |
| Currywurst | Alice | Alice | 45 |
| Souvenir | Alice | Alice | 35 |
| Coffee | Alice | Alice | 30 |
| Airbnb | Alice | Alice, Bob, Carol (total) | 1575 |
| Dinner | Bob | Alice, Bob (per person) | 207 each |
| Taxi | Carol | Alice, Carol (total) | 90 |
| Beer | Bob | Bob, Carol (total) | 60 |

| ID | Precondition | Steps | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| BB-F86 | No expenses | Open Budget | "Spent 0 kr". **+ Add expense**. "No personal payments yet." Every other member is listed as **Settled**. | | |
| BB-F87 | The expenses above | Open Budget | The card shows "1.507 / 3.000 kr", "Spent 1.027 kr", "Planned 480 kr", "Left 1.493 kr" | | |
| BB-F88 | Same | Look at **Personal payments** | The 3 newest of the 4 personal payments, each with the "You" avatar, "Only for you · date" and the amount. "Show all 4 payments ▾" below. | | |
| BB-F89 | Same | Click **Show all 4 payments ▾**, then **Show fewer ▴** | All 4 are shown, then 3 again | | |
| BB-F90 | Same | Look at **Shared with others** | bob: "Owes you 318 kr". carol: "Owes you 480 kr". dave: "Settled". One card per person, sorted by name (the app shows usernames). | | |
| BB-F91 | Same | Click Bob | His card opens: Dinner "Paid by bob · your share 207 kr −207 kr", Airbnb "Paid by you · bob's share 525 kr +525 kr", "Net: bob owes you 318 kr". Beer is not listed (Alice is not part of it). | | |
| BB-F92 | Same | Click dave | Nothing opens (no expenses between you) | | |
| BB-F93 | Same | Look at the pencils | Shown on the personal payments and on Airbnb. Not on Dinner or Taxi (Bob and Carol added and paid them). | | |
| BB-F94 | Same | Click the pencil on Airbnb | The edit expense page for Airbnb opens | | |
| BB-F95 | Same | Click **+ Add expense**, add "Zoo", 400, total, split between all four | Back on Budget: "Spent 1.127 kr". bob owes 418 kr, carol 580 kr, dave 100 kr. | | |
| BB-F96 | Same | Log in as Bob and open Budget | Bob has no budget, so **+ Add your budget** is shown, but the expense sections are too. alice: "You owe 318 kr". | | |
| BB-F97 | Only Alice on the trip | Open Budget | "Nobody else is on this trip yet." | | |
| BB-F98 | WebApi stopped after a trip switch | Switch trip | "We couldn't load the budget…" with **Try again** | | |
| BB-F99 | An expense of 100 split between Alice, Bob and Carol, paid by Alice | Open Budget | Bob and Carol each owe 33.33 or 33.34 kr. Together with Alice's share it adds up to 100. | | |

### 1.7 Navigation

| ID | Precondition | Steps | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| BB-F83 | Logged in, Rome selected | Look at the menu on desktop (sidebar) and on a phone-width screen (bottom bar) | Both have My trips, Activities, Emergency, Budget and Account. Activities, Emergency and Budget lead to Rome. | | |
| BB-F84 | – | Open My trips, an activities page, a budget page | The matching menu item is highlighted each time | | |
| BB-F85 | Logged in / logged out | Look at the sidebar and bottom bar | Logged in: no **Sign in** or **Sign up**. Logged out: both are shown. Log out is on the Account page (BB-F21f). | | |

---

## 2. White-box test cases

### 2.1 Helpers (xUnit)

`ActivityFormatting.When`:

| ID | Input (date, start, end) | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|
| WB-F01 | 2027-05-02, 19:00, 21:30 | `"Sun 2 May · 19:00 – 21:30"` | | |
| WB-F02 | 2027-05-02, 19:00, – | `"Sun 2 May · 19:00"` | | |
| WB-F03 | –, –, 21:30 | `"until 21:30"` | | |
| WB-F04 | 2027-05-02, –, – | `"Sun 2 May"` | | |
| WB-F05 | –, –, – | `null` | | |

`ActivityFormatting.Details`:

| ID | Input (location, price) | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|
| WB-F06 | "Trastevere", 25 | `"Trastevere · 25 kr / person"` | | |
| WB-F07 | –, 0 | `"Free"` | | |
| WB-F08 | –, 12.5 | `"12.5 kr / person"` | | |
| WB-F09 | "  ", – | `null` | | |

`ActivityFormatting.FindOverlapping` (the double loop compares every pair once):

| ID | Covers | Activities | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-F10 | loop 0 | `[]` | empty | | |
| WB-F11 | loop 1 | one timed activity | empty | | |
| WB-F12 | overlap | 1: 10:00–12:00, 2: 11:00–13:00, same date | `{1, 2}` | | |
| WB-F13 | boundary: touching | 10:00–11:00 and 11:00–12:00 | empty | | |
| WB-F14 | no end time → +1 h | 10:00 (no end) and 10:59–11:30 | `{1, 2}` | | |
| WB-F15 | different date | same times, different dates | empty | | |
| WB-F16 | filtered out | one without a date, one without a start time | empty | | |
| WB-F17 | three-way | A overlaps B, C overlaps nothing | `{A, B}` | | |
| WB-F18 | **midnight** | 23:30 (no end) and 23:45–23:55, same date | Expected `{1, 2}`. **Fails today:** `23:30.AddHours(1)` wraps to `00:30`, so the first activity "ends" before it starts and never overlaps anything. | | |

`TripFormatting`, `Stamp`, `NavSections`:

| ID | Unit | Input | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-F19 | `DateRange` | no dates | `null` | | |
| WB-F20 | `DateRange` | only start 2026-12-05 / only end | `"5 Dec 2026"` | | |
| WB-F21 | `DateRange` | 2026-12-05 – 2026-12-07 | `"5 – 7 Dec 2026"` | | |
| WB-F22 | `DateRange` | 2027-06-28 – 2027-07-04 | `"28 Jun – 4 Jul 2027"` | | |
| WB-F23 | `DateRange` | 2026-12-28 – 2027-01-03 | `"28 Dec – 3 Jan 2027"`. The start year is left out; see observations. | | |
| WB-F24 | `Meta` | destination and dates; only destination; neither | `"Berlin · 5 – 7 Dec 2026"`; `"Berlin"`; `""` | | |
| WB-F25 | `Stamp.LabelFor` | `"Berlin, Tyskland"`, any fallback | `"BERLIN"` | | |
| WB-F26 | `Stamp.LabelFor` | `null`, `"Weekend somewhere"` | `"WEEKEND"` | | |
| WB-F27 | `Stamp.LabelFor` | `"  "`, `""` | `""` | | |
| WB-F28 | `Stamp.ColorFor` | 0, 1, 4, 5, -1 | Pink, Cyan, Pink, Cyan, Cherry (no exception for negative ids) | | |
| WB-F29 | `NavSections.Get` | `"trips/5/activities?x=1"`, `"trips/5/budget"`, `"trips"`, `""`, `"Trips/5/ACTIVITIES"` | Activities, Budget, Trips, Trips, Activities | | |

### 2.2 `SelectedTripState` (xUnit)

| ID | Covers | Setup / call | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-F30 | `UpdateTrips`, default | trips starting 06-01, null, 05-01 | `DefaultTripId` = the 05-01 trip. `SelectedTripId` = default. `OnChange` raised once. | | |
| WB-F31 | `UpdateTrips`, no change | call again with the same trips | `OnChange` **not** raised | | |
| WB-F32 | `UpdateTrips`, tie on date | two trips on 05-01 named "B" and "A" | default is "A" (sorted by name after date) | | |
| WB-F33 | `UpdateTrips`, empty | `[]` | `SelectedTripId` null | | |
| WB-F34 | `Select` | `Select(7)` | `ManualTripId` 7, `IsManual` true, `SelectedTripId` 7, `OnChange` raised | | |
| WB-F35 | `Select`, same id | `Select(7)` twice | `OnChange` raised once | | |
| WB-F36 | `Unselect` | after `Select(7)`; and when nothing is selected | back to default and `OnChange`; nothing and no event | | |
| WB-F37 | `UpdateTrips`, selected trip removed | `Select(7)`, then trips without 7 | `ManualTripId` null, `OnChange` raised | | |
| WB-F38 | `OrderForDisplay` | no manual; manual = third trip; manual id not in list | sorted; that trip first, the rest sorted; sorted | | |

### 2.3 Calling the API (xUnit with a fake `HttpMessageHandler`)

| ID | Unit | Covers | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-F39 | `AddBearerToken` | no tokens | No `Authorization` header | | |
| WB-F40 | `AddBearerToken` | expiry in the past / exactly now | No header | | |
| WB-F41 | `AddBearerToken` | blank token | No header | | |
| WB-F42 | `AddBearerToken` | valid, not expired | `Bearer <token>` | | |
| WB-F43 | `SendAuthorizedAsync` | body null / body set | No content / JSON content of the body's real type | | |
| WB-F43a | `SendAuthorizedAsync` | `GetValidAccessTokenAsync` returns null | `HttpRequestException` with `StatusCode` 401, and **no** request is sent | | |
| WB-F43b | `SendAuthorizedAsync` | valid token | `Authorization: Bearer <token>` taken from `TokenStore.GetValidAccessTokenAsync` | | |
| WB-F44 | `SendAuthorizedAsync` | handler returns 404 | `ApiException` (an `HttpRequestException`) with `StatusCode` 404 | | |
| WB-F44a | `SendAuthorizedAsync` | 409 with `{"detail": "bob has already been invited"}` | `ApiException.Detail` and `Message` are that text | | |
| WB-F44b | `SendAuthorizedAsync` | 500 with an empty or non-JSON body | `ApiException` with `Detail` null | | |
| WB-F45 | `HttpAuthService.LoginAsync` | 200 with a body / 200 with `null` / 401 | `LoginResponse` / `Exception` "Could not log in" / `HttpRequestException` 401. Body sent as `usernameOrEmail` and `password` to `/api/users/login`. | | |
| WB-F46 | `HttpAuthService.RegisterAsync` | 201 / 409 | returns / `HttpRequestException` 409 | | |
| WB-F47 | `HttpTripService.GetMyTripsAsync`, `HttpActivityService.GetActivitiesAsync`, `HttpInviteService.GetPendingInvitesAsync` | body `null` | empty list | | |
| WB-F48 | `HttpTripService.CreateTripAsync` | request with `Name = "Rome"` | JSON has `"title": "Rome"` (the `JsonPropertyName`) and goes to `POST /api/trips` | | |
| WB-F49 | `HttpActivityService.VoteAsync` / `RemoveVoteAsync` | – | `POST` / `DELETE` to `/api/activities/{id}/vote` | | |
| WB-F50 | `HttpBudgetService.GetBudgetSummaryAsync` | `{"budget": null, ...}` / `{"budget": 0, ...}` / body `null` | `Budget` null / `Budget` 0 / `Exception` | | |
| WB-F51 | `HttpBudgetService.SetBudgetAsync` | `null` / `0` | `PUT /api/trips/{id}/budget` with `{"budget": null}` / `{"budget": 0}` | | |
| WB-F52 | `CurrentUser` | no tokens / a token from the WebApi for user 9 "alice" / a token whose id claim is not a number | `Id` 0 and `Name` "" / 9 and "alice" / `Id` 0 | | |
| WB-F53 | `CustomAuthStateProvider` | `SetAuthenticatedUser`, then `SetAnonymousUser` | authenticated with the claims, then anonymous. `AuthenticationStateChanged` raised both times. | | |

`TokenStore` (fake `IJSRuntime` for `sessionStorage`, fake `IAuthService`):

| ID | Covers | Setup | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-F53a | `InitializeAsync`, nothing stored | `getItem` returns null | `Tokens` null, anonymous | | |
| WB-F53b | `InitializeAsync`, valid tokens | stored login, access token valid for 10 minutes | `Tokens` set, authenticated, no refresh call | | |
| WB-F53c | `InitializeAsync`, broken JSON | `getItem` returns `"{"` | `Tokens` null, `removeItem` called | | |
| WB-F53d | `InitializeAsync` twice | – | `getItem` called once | | |
| WB-F53e | `GetValidAccessTokenAsync`, boundary | access token expires in 31 s / 29 s | returned as is / refreshed (refreshing starts 30 s before expiry) | | |
| WB-F53f | refresh, success | access token expired, refresh token valid, `RefreshAsync` returns a login | new login saved with `setItem`, returned | | |
| WB-F53g | refresh, 401 | `RefreshAsync` throws 401 | null, tokens cleared | | |
| WB-F53h | refresh, other error | `RefreshAsync` throws 500 | tokens cleared and the exception passed on | | |
| WB-F53i | refresh token expired | `RefreshTokenExpiry` in the past | null, tokens cleared, `RefreshAsync` not called | | |
| WB-F53j | concurrency | two calls at once with an expired access token | `RefreshAsync` called once (the lock) | | |
| WB-F53k | `LogoutAsync` | refresh token set / `LogoutAsync` throws | API logout called, tokens cleared / tokens still cleared | | |

### 2.4 Form models (xUnit with `Validator.TryValidateObject`)

| ID | Model | Input | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-F54 | `RegisterFormModel` | valid | valid | | |
| WB-F55 | `RegisterFormModel` | all empty | four errors | | |
| WB-F56 | `RegisterFormModel` | password 5 chars / missing a kind / `_` as symbol | `MinLength` error / regex error / regex error | | |
| WB-F57 | `RegisterFormModel` | repeat differs | `Compare` error on `RepeatPassword` | | |
| WB-F58 | `RegisterFormModel` | email `a@b` | valid on the page (the server rejects it) | | |
| WB-F59 | `LoginFormModel` | empty / `"  "` / set | invalid / invalid / valid | | |
| WB-F60 | `BudgetFormModel` | null; -1; 0; 100.000.000; 100.000.001 | invalid; invalid; valid; valid; invalid | | |
| WB-F61 | `TripRequest` | empty name; budget -1; budget 0 | invalid; invalid; valid | | |
| WB-F62 | `CreateActivityRequest` | empty name; price -0.01; price 0 | invalid; invalid; valid | | |

### 2.5 Login and register pages (bUnit)

`Login.LoginAsync`:

```
 D1 loading                         ── true ──> return                                 [P1]
 2  loading = true; error = null
 3  login = AuthService.LoginAsync(...)
 D2 login.Expiry <= UtcNow          ── true ──> error "The login token has expired."   [P2]
 4  SetTokens; SetAuthenticatedUser; clear password; NavigateTo("/trips")              [P3]
 C1 HttpRequestException 401        ──> "Incorrect username or password."              [P4]
 C2 HttpRequestException 422        ──> "Please check your login details."             [P5]
 C3 any other exception             ──> "Unable to log in. Please try again."          [P6]
 F  loading = false
```

| ID | Path | Fake `IAuthService` | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-F63 | P1 | a login that never finishes; submit twice | `LoginAsync` called once. The button is disabled and says "Logging in...". | | |
| WB-F64 | P2 | returns a login whose expiry has passed | The error shows. Tokens not stored. No navigation. | | |
| WB-F65 | P3 | returns a valid login | `TokenStore.SetTokensAsync` called, auth state authenticated, password field empty, navigated to `/trips` | | |
| WB-F65a | P3 with invite | as WB-F65, page opened as `/login?invite=abc` | navigated to `/invite/abc` | | |
| WB-F66 | P4 | throws `HttpRequestException(401)` | "Incorrect username or password." | | |
| WB-F67 | P5 | throws `HttpRequestException(422)` | "Please check your login details." | | |
| WB-F68 | P6 | throws `HttpRequestException(500)`; throws `TaskCanceledException` | "Unable to log in. Please try again." | | |
| WB-F69 | finally | any of the above | The button is enabled again afterwards | | |

`Register.RegisterAsync`: the same guard, 409 → "That username or email is already in use.",
422 → "Please check your registration details.", other → "Unable to create account. Please try
again.", and only when there is no error: both password fields cleared and navigation to `/login`.

| ID | Path | Fake | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-F70 | guard | slow register, submit twice | called once | | |
| WB-F71 | success | returns | Passwords cleared, navigated to `/login` | | |
| WB-F72 | 409 / 422 / other | throws each | the matching message, **no** navigation, passwords kept | | |
| WB-F73 | invalid form | empty fields | `RegisterAsync` not called | | |

### 2.6 Trip pages and components (bUnit)

| ID | Unit | Covers | Fakes / setup | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|---|
| WB-F74 | `MyTrips.LoadAsync` | success | 2 trips, 1 invite | "Pending invites (1)", two `TripCard`s, `State.UpdateTrips` called | | |
| WB-F75 | `MyTrips.LoadAsync` | no invites, no trips | `[]`, `[]` | No invites section, the "no trips yet" card | | |
| WB-F76 | `MyTrips.LoadAsync` | error | trips call throws | the error card; clicking **Try again** calls both services again | | |
| WB-F77 | `MyTrips.DeclineAsync` | success / error | decline returns / throws | card removed / error shown and card kept | | |
| WB-F78 | `MyTrips` + `TripCard` | select state | manual = trip 2 | Trip 2 first with **✓ Selected**. No **Next up** anywhere. | | |
| WB-F79 | `TripCard` | `ShowSelect` branches | `IsSelected` with and without `OnUnselect`; `IsNextUp`; neither | Unselect button / "✓ Selected" text / "Next up" / "○ Select" | | |
| WB-F80 | `MyTrips` | `State.OnChange` | raise the event; dispose the page | re-renders; handler removed after dispose | | |
| WB-F81 | `CreateTrip.CreateTripAsync` | success / error | create returns / throws | navigated to `/trips` / "We couldn't create your trip. Try again." and the button enabled again | | |
| WB-F82 | `EditTrip.OnInitializedAsync` | found / not found / error | trips with id 5 / without / throws | form filled from trip 5 / "Trip not found." / "We couldn't load your trip. Try again." | | |
| WB-F83 | `EditTrip.UpdateTripAsync` | success / error | update returns / throws | navigated to `/trips` / "We couldn't update your trip. Try again." | | |
| WB-F84 | `TripSwitcher` | one trip / several | `Trips.Count` 1 / 3 | No toggle / **Change ▾** that opens the list | | |
| WB-F85 | `TripSwitcher.Choose` | same trip / other trip | click the current / another | list closes, no callback / list closes and `OnTripSelected` called | | |
| WB-F86 | `TripSwitcher` | no match | `SelectedTripId` not in the list | "No trip selected" | | |

### 2.7 Activity pages and components (bUnit)

`Activities.LoadAsync`:

```
 D1 TripId is null ─ D2 State.SelectedTripId set ── true ──> redirect to trips/{id}/activities   [P1]
                                                ── false ─> noTrips                               [P2]
 3  load trips and activities together
 D3 trip id not in the user's trips ── true ──> notFound                                          [P3]
 D4 SelectedTripId != TripId        ── true ──> State.Select(TripId)
 5  sort: votes desc, no date last, date, start time; FindOverlapping                            [P4]
 C1 exception                        ──> error                                                   [P5]
```

| ID | Path | Fakes / setup | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-F87 | P1 | route `/activities`, trips exist | `NavigateTo("trips/{id}/activities", replace: true)` | | |
| WB-F88 | P2 | route `/activities`, no trips | "You don't have any trips yet…" | | |
| WB-F89 | P3 | `/trips/99/activities`, 99 not in trips | "We couldn't find this trip." | | |
| WB-F90 | D4 true / false | selected 1, route 2 / selected 2, route 2 | `State.Select(2)` called / not called | | |
| WB-F91 | P4 sort | votes 0/2/2, dates null/05-02/05-01 | the 2-vote 05-01, the 2-vote 05-02, then the 0-vote | | |
| WB-F92 | P4 empty | `[]` | "No activities yet…" with an add link | | |
| WB-F93 | P5 | activities call throws | "We couldn't load the activities…" | | |
| WB-F94 | route change | change `TripId` 1 → 2 | `LoadAsync` runs again for trip 2 | | |

`Activities.ToggleVoteAsync`:

| ID | Covers | Setup | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-F95 | guard | a vote in progress, click another card | second click ignored | | |
| WB-F96 | not voted → vote | caller not in `Voters` | `VoteAsync` called; card replaced with the result; order unchanged | | |
| WB-F97 | voted → remove | caller in `Voters` | `RemoveVoteAsync` called | | |
| WB-F98 | `Voters` null | `Voters = null` | treated as not voted, no exception | | |
| WB-F99 | error | service throws | "Your vote wasn't saved. Try again."; `votingId` reset | | |
| WB-F100 | `IsVoting` | while saving | that card's `VoteButton` is disabled | | |

`ActivityCard` and `VoteButton`:

| ID | Covers | Input | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-F101 | `VotesLabel` | voted, count 1 / voted, count 4 / not voted, count 0 / not voted, count 3 | "You voted" / "You + 3 voted" / "No votes yet" / "3 voted" | | |
| WB-F102 | `OrderedVoters` | voters [2, 9, 3], current user 9 | avatars 9 (marked as you), 2, 3 | | |
| WB-F103 | `MaxAvatars` | 6 voters | 4 avatars | | |
| WB-F104 | `SuggestedByText` | suggested by the current user / someone else | "you" / their name | | |
| WB-F105 | optional parts | `HasOverlap`; `ShowDetails` with and without details; `ShowEdit`; no date or time | badge; details line or none; edit button; no "when" line | | |
| WB-F106 | `VoteButton` | `HasVoted` true / false | "Voted", `aria-pressed="true"`, voted class / "Vote", `aria-pressed="false"` | | |
| WB-F107 | `AddActivity.SelectCategory` | select Food; select Food again; select Food then Culture | Food; none; Culture | | |
| WB-F108 | `AddActivity.CreateActivityAsync` | success / error | navigated to `/trips/{id}/activities` / error message | | |
| WB-F108a | `Activities` + `ActivityCard` | `ShowEdit` | suggested by the current user / someone else | Edit button / none | | |
| WB-F108b | `EditActivity` load | activity on this trip / other trip / throws | form filled with every field / "This activity does not belong to this trip." / "We couldn't load the activity." | | |
| WB-F108c | `EditActivity` save, link | `example.com` / `ftp://x` / empty / `https://x.dk` | error, no call / error, no call / saved / saved | | |
| WB-F108d | `EditActivity` save, times | end before start | "End time cannot be before start time.", no call | | |
| WB-F108e | `EditActivity` save, responses | success / 403 / 422 / other | navigated to the list / "Only the creator can edit this activity." / "Please check the activity details." / "We couldn't update your activity. Try again." | | |

### 2.8 Budget page and `PersonalBudget` (bUnit)

`PersonalBudget` (`Left = Budget − Spent − Planned`, over when `Left < 0`):

| ID | Covers | Budget / Spent / Planned | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-F109 | normal | 3000 / 0 / 480 | "480 / 3.000 kr", "Left 2.520 kr", planned width `16`, not over | | |
| WB-F110 | boundary: exactly used | 480 / 0 / 480 | "Left 0 kr", width `100`, **not** over | | |
| WB-F111 | over | 400 / 0 / 480 | "Left -80 kr", over class and note, planned width clamped to `100` | | |
| WB-F112 | budget 0, nothing planned | 0 / 0 / 0 | widths `0` (no division by zero), not over | | |
| WB-F113 | budget 0, planned | 0 / 0 / 100 | planned width `100`, over | | |
| WB-F114 | spent + planned over 100 % | 1000 / 600 / 600 | spent `60`, planned `40` (fills the rest, never past 100) | | |
| WB-F115 | formatting | 12345.6 / 0 / 0, then 3 / 0 / 1 | "12.346 kr", then a planned width of `33.33` (a dot, not a Danish comma) | | |

`Budget.LoadAsync` and the form:

| ID | Covers | Fakes / setup | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-F116 | redirect | route `/budget`, trips exist | `NavigateTo("trips/{id}/budget", replace: true)` | | |
| WB-F117 | no trips | route `/budget`, `[]` | no-trips card | | |
| WB-F118 | not found | trip not in the list | "We couldn't find this trip." The summary and the expenses are **not** requested. | | |
| WB-F119 | `HasBudget` false | summary `Budget = null` | **+ Add your budget**, no `PersonalBudget` | | |
| WB-F120 | `HasBudget` true with 0 | summary `Budget = 0` | `PersonalBudget` with budget 0, **Change budget** | | |
| WB-F121 | error | summary throws; expenses throw | "We couldn't load the budget…" either way | | |
| WB-F122 | `OpenForm` | budget null / 3000 | amount empty, title "Add your budget", no Remove / amount 3000, "Change your budget", Remove shown | | |
| WB-F123 | `SaveAsync` | amount 0 | `SetBudgetAsync(trip, 0)`, then the summary is loaded again and the dialog closes | | |
| WB-F124 | `RemoveAsync` | – | `SetBudgetAsync(trip, null)` | | |
| WB-F125 | guard | save in progress, click Save again | called once; all three buttons disabled and Save says "Saving…" | | |
| WB-F126 | save error | `SetBudgetAsync` throws | "We couldn't save your budget. Try again.", dialog stays open | | |
| WB-F127 | `CloseForm` | click Cancel | dialog hidden, service not called | | |
| WB-F128 | spent | summary `Spent = 1027`, `Budget = 3000` | `PersonalBudget` gets `Spent` 1027 (no longer 0) | | |
| WB-F129 | personal payments, 0 / 3 / 4 | 0 / 3 / 4 personal payments | "No personal payments yet." / 3 rows, no toggle / 3 rows and "Show all 4 payments ▾" | | |
| WB-F130 | show all toggle | 4 payments, click the toggle twice | 4 rows and "Show fewer ▴", then 3 rows | | |
| WB-F131 | toggle reset | show all, then switch trip | the new trip starts with 3 rows | | |
| WB-F132 | balances, none | only the user on the trip | "Nobody else is on this trip yet." | | |
| WB-F133 | balance row, no lines | a member with no shared expenses | `ParticipantBalanceRow` without `ChildContent` (cannot open), "Settled" | | |
| WB-F134 | balance row, lines | a member with two shared expenses | the row can open and has two `BalanceExpenseLine`s | | |
| WB-F135 | edit pencil | expense created by the user / paid by the user / neither | pencil / pencil / no pencil | | |
| WB-F136 | `EditExpense` | click a pencil on expense 7 of trip 3 | `NavigateTo("trips/3/budget/expenses/7/edit")` | | |
| WB-F137 | add link | trip 3 | **+ Add expense** links to `trips/3/budget/expenses/new` | | |

### 2.9 Coverage summary

| Units | Covered by |
|---|---|
| `ActivityFormatting`, `TripFormatting`, `Stamp`, `NavSections` | WB-F01 – WB-F29 |
| `SelectedTripState` | WB-F30 – WB-F38 |
| `AuthorizationHelper`, `Http*Service`, `CurrentUser`, `CustomAuthStateProvider` | WB-F39 – WB-F53 |
| Form models | WB-F54 – WB-F62 |
| `Login`, `Register` | WB-F63 – WB-F73 |
| `MyTrips`, `TripCard`, `CreateTrip`, `EditTrip`, `TripSwitcher` | WB-F74 – WB-F86 |
| `Activities`, `ActivityCard`, `VoteButton`, `AddActivity` | WB-F87 – WB-F108 |
| `PersonalBudget`, `Budget` | WB-F109 – WB-F137 |
| `ExpenseBalances`, `ExpenseRow` | WB-F138 – WB-F149 |
| `TokenStore` | WB-F53a – WB-F53k |
| `EditActivity` | WB-F108a – WB-F108e |
| `InvitePeople`, `AcceptInvite`, `InviteLanding`, `Account` | WB-F150 – WB-F161 |

### 2.10 `ExpenseBalances` and `ExpenseRow` (xUnit and bUnit)

`ExpenseBalances` (`me` = 1):

| ID | Unit | Input | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-F138 | `PersonalPayments` | paid by 1, shares [1] | included | | |
| WB-F139 | `PersonalPayments` | paid by 1, shares [1, 2]; paid by 2, shares [1]; paid by 1, no shares | none included | | |
| WB-F140 | `WithOthers`, you paid | paid by 1, shares 1: 525, 2: 525 | person 2: one line `PaidByYou`, share 525, balance +525 | | |
| WB-F141 | `WithOthers`, they paid | paid by 2, shares 1: 207, 2: 207 | person 2: one line not `PaidByYou`, share 207, balance −207 | | |
| WB-F142 | `WithOthers`, net | WB-F140 and WB-F141 together | person 2: two lines, balance +318 | | |
| WB-F143 | `WithOthers`, third person paid | paid by 2, shares 2 and 3 only | no lines for 2 or 3 (you are not part of it) | | |
| WB-F144 | `WithOthers`, members without expenses | members 1, 2, 3, no expenses | persons 2 and 3 with balance 0 and no lines; you are not listed | | |
| WB-F145 | `WithOthers`, former member | a share for user 9 who is not in the members list | person 9 is listed with the name from the expense | | |
| WB-F146 | `WithOthers`, order | members "bo", "Ann", "carl" | Ann, bo, carl (ignores case) | | |
| WB-F147 | `CanEdit` | created by 1 / paid by 1 / neither | true / true / false | | |
| WB-F148 | `ExpenseRow` `IsYou` and `Note` | `IsYou`, `Note = "Only for you"`, date 5 Dec | avatar "You", sub line "Only for you · 5 Dec" | | |
| WB-F149 | `ExpenseRow` defaults | no `Note`, `ShowPaidBy` true / false | "Paid by Emre · 5 Dec" / "5 Dec" | | |

### 2.11 Invite and account pages (bUnit)

| ID | Unit | Covers | Expected result | Actual result | Pass/Fail |
|---|---|---|---|---|---|
| WB-F150 | `InvitePeople` load | trip in the list / not / throws | form shown / "Trip not found." / "Unable to load trip. Please try again." | | |
| WB-F151 | `InvitePeople.SendInviteAsync` | blank recipient; already sending | no call | | |
| WB-F152 | `InvitePeople.SendInviteAsync` | 2 invites back / 0 back / `ApiException` 404 or 409 with a detail / without one / 422 / other | "Invitation sent." and field cleared / "No new invitation was created." / the detail text / "That person can't be invited." / "Please enter a valid email or username." / "Unable to send invitation. Please try again." | | |
| WB-F153 | `InvitePeople.GenerateLinkAsync` | success / error | absolute `…/invite/{token}` with the token URL-escaped, and the expiry / "Unable to generate invitation link." | | |
| WB-F154 | `InvitePeople.CopyLinkAsync` | no link / `JSException` | nothing / "Unable to copy link. Please copy it manually." | | |
| WB-F155 | `AcceptInvite` load | invite in the pending list / not / throws | shown / "This invitation is no longer available." / "Unable to load invitation. Please try again." | | |
| WB-F156 | `AcceptInvite` accept and decline | success / error; a second click while busy | navigated to `/trips` / the matching "Unable to … invitation" message; ignored | | |
| WB-F157 | `InviteLanding.JoinTripAsync` | blank code / no valid session | "Invalid invitation link." / navigated to `/login?invite={code}` | | |
| WB-F157a | `InviteLanding` on load | `GetValidAccessTokenAsync` returns a token (also after renewing it) / null / throws | **Join trip** / **Create account** and **Log in** / the same as null | | |
| WB-F158 | `InviteLanding.JoinTripAsync` | success / 401 / 404, 409 (expired), 410, 422 / other | `/trips` / login page / "This invitation link is invalid or has expired." / "Unable to join the trip. Please try again." | | |
| WB-F159 | `Account` load | no tokens / success / throws | "Log in to see your account." / form filled, empty name falls back to the username / load error | | |
| WB-F160 | `Account` save | nothing changed / email changed only in case / success / 403 / 409 / 422 / other | "There are no changes to save." / same / "Your details are saved." / "That password is wrong." / in use / "Please check your details." / "We couldn't save your changes. Try again." | | |
| WB-F161 | `Account.LogOutAsync` | refresh token set / not set | API logout called, tokens cleared, `/login` / no API call, tokens cleared, `/login` | | |

## 3. Observations

These came up while writing the cases. The black-box cases marked **Today** fail until they are fixed.

- **The login lives in `sessionStorage` (BB-F19a).** It survives a reload but not a new tab. That is a deliberate trade-off (safer than `localStorage`), but worth knowing when testing.
- **Pages don't require a login (BB-F21).** No page has `[Authorize]`, so a logged-out user sees load errors instead of the login page.
- **Some rules are only checked by the server (BB-F07, BB-F08, BB-F28, BB-F44).** The page then shows a general error instead of an error under the field. The register form doesn't check for `@` in the username or require a dot in the email. The trip form doesn't check that the end date is after the start date, and the activity form doesn't check the times.
- **Overlap check at midnight (WB-F18).** An activity starting after 23:00 without an end time never overlaps anything, because adding one hour wraps past midnight.
- **Budget form message (BB-F77, WB-F60).** Over 100.000.000 gives "The budget cannot be negative.". The message should cover both limits.
- **Date range across a new year (WB-F23).** "28 Dec – 3 Jan 2027" doesn't show that the trip starts in 2026.
- **Edit trip has no endpoint (BB-F35).** `HttpTripService.UpdateTripAsync` calls `PUT /api/trips/{id}`, which the WebApi doesn't have.
- **A failed vote hides the list (BB-F57).** The error card replaces the activities until **Try again** reloads them.
- **The expense lists are worked out in the browser (WB-F138 – WB-F147).** Spent comes from the server, but personal payments and balances are calculated by `ExpenseBalances` from the expense list. They can only disagree if that rule changes on one side.
