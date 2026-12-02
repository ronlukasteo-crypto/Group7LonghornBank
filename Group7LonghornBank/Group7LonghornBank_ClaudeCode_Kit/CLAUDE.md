# CLAUDE.md - Longhorn Bank & Trust (MIS 372T WebAI, Team 7)

Read this whole file at the start of every session. Phase 1 (models + seeding) is done.
**This is Phase 2: building the functionality.**

Team: **Sadien** Hirzallah · **Lukas** Ronningen · **Preston** Tu · **Heidi** Thomas

Contents: 0 Session protocol · 1 Project · 2 Ground rules · 3 Business rules & decisions ·
4 Coding conventions · 5 Shared contracts (routes, helpers, navbar, Program.cs) · 6 File ownership ·
7 Task list by team member · 8 Requirements coverage checklist · 9 Commands · 10 Reference files

---

## 0. Start-of-session protocol (do this before anything else)

1. **Identify the team member.** The user must say who they are: Sadien, Lukas, Preston, or Heidi.
   If they haven't, reply only: "Which team member are you: Sadien, Lukas, Preston, or Heidi?"
   Do not read code, plan, or write anything until you know.
2. **Stay in that person's lane.** Only do tasks listed under that person in §7, and only create or
   edit files that §6 assigns to them.
   - Reading any file is always fine. Editing another member's file is never fine, even for a
     "tiny fix". Describe the fix instead so the user can pass it to the owner.
   - If a request belongs to someone else, say: "That's <Name>'s task (<ID>), and <file> belongs to
     them. I can explain how it connects to your work, but I won't edit it." Then stop.
   - If the user says the team reassigned a task, ask them to confirm the other member agreed, then
     proceed and note the reassignment in your phase summary.
3. **Pick the task.** The user names a task ID (for example "Do L3"). If they don't, list their
   unfinished tasks in build order (§7.0) and ask which one.
4. **Read before you write.** For every task, first read: the task block in §7, the rules it cites in
   §3, the matching examples in §4, and every existing file it touches. Always skim `Models/`,
   `DAL/AppDbContext.cs`, `Utilities/`, `Services/`, and the controller you are extending.
   **The code is the source of truth for names.** If this file says `ApprovalStatus` but the model
   says `Status`, use the model's name and mention the mismatch in your summary.
5. **Check dependencies.** If the task calls a shared model property or service (§5.2) that isn't in the code
   yet, stop and tell the user who owns it. Never write a temporary copy of someone else's code.
   **Never create static helper classes or add files to `Utilities/`** (only the template's `AddUser.cs`
   lives there). Business rules go on the models or in private controller methods (§4.2 "Where business
   rules live"). If a task block or example below seems to call for a helper class, follow §4.2 instead.
6. **Work in small phases.** Split each task into 2-4 phases (for example: view model + GET action;
   POST action + business rules; view polish + testing). At the end of every phase:
   1. List the files you created or changed.
   2. Explain the 2-4 most important ideas in plain language, using course vocabulary (scalar vs.
      navigation property, foreign key, DbSet, migration vs. seeding, `Include`/`ThenInclude`,
      model binding, view model, route value, ViewBag, enum, `[Authorize]`).
   3. List any `// NOT FROM CLASS:` code you used and why (see §4.1).
   4. Run `dotnet build`, fix all errors, then report the result.
   5. Give the manual test steps (from the task's "Done when" list) that this phase makes testable.
   6. Suggest a commit message that starts with the task ID (`L3: deposit page with IRA limit`).
      Do not commit or push.
   7. Stop and wait for the user to say "continue".

---

## 1. What this project is

- A C# ASP.NET Core MVC website for the MIS 372T final project (Longhorn Bank & Trust, spec v1.2).
  **Due Monday Dec 7, 12:00 noon**: link to the Azure site + zipped MVC project on Canvas.
- Stack: ASP.NET Core MVC, Razor views, Entity Framework Core, SQL Server on Azure, ASP.NET Core
  Identity, Bootstrap. At least one AI feature that calls an external AI API at runtime (Gemini, as in HW6).
- The project started from the course **Identity Template**, which provides `Program.cs` (Identity +
  connection string), `DAL/AppDbContext.cs` (inherits `IdentityDbContext<AppUser>`), `Models/AppUser.cs`,
  `AccountController` with register/login/logout views, `RoleAdminController`, `SeedController`, and the
  `Seeding/` folder. Extend these. Never rebuild them.
- Phase 1 built the 8 entities from the team's corrected ERD (AppUser, Account, Transaction, Dispute,
  Stock, StockType, StockHolding, StockSale) and seeded all data from "Seeding Data - Longhorn Bank V2.xlsx".
- Requirement sources, highest priority first: (1) official Slack clarifications in #final-project,
  (2) the Milestone 3 Q&A answer sheet (`project_details.pdf`, cited here as "Q#"), (3) the project spec
  (`Longhorn_Bank_Project.docx`), (4) the team's ERD guide, wireframes, and process flow.
  §3 already reconciles these sources. Follow §3.

---

## 2. Ground rules

**Always ask before you:**
- run `dotnet ef migrations add`, `dotnet ef database update`, `dotnet ef database drop`, or anything
  else that changes a database
- change a model in a way that changes the database (new stored property, new class, new enum member,
  renamed property). Get-only calculated properties need no migration, but they still belong to that
  model's owner (§6)
- delete or rename existing files
- add, remove, or upgrade NuGet packages (use the versions already in the .csproj)
- edit `Program.cs` (only the lines listed in §5.4 may be added, by the person listed)
- `git commit`, `git push`, merge, or change branches

**Never:**
- edit, print, or copy the connection string, any password, or any API key. Keys live in
  `dotnet user-secrets` locally and in Azure App Service configuration. Never in code, views,
  `appsettings.json`, or git
- add rows to, change, or "clean up" seed data or the seeding classes. Graders count rows and check values
- create Delete actions or Delete views anywhere (no deleting users, accounts, transactions, disputes,
  stocks, or stock types). Records are marked inactive instead
- leave test users or test records in the database. If you create test data, say so in your summary so
  the team re-seeds before submission (§7.5)
- edit files owned by another team member (§6)
- write code the student can't explain. Every line must be defensible
  (course AI standard: use it → inspect it → test it → understand it → remain responsible for it)

**When something is unclear or sources conflict:** check §3. If §3 doesn't settle it, stop, describe
the conflict in one or two sentences, give a recommendation, and wait. Don't guess.

---

## 3. Business rules and decisions (single source of truth)

### 3.1 Data facts from Phase 1 (verify against the code once, then rely on them)

| Topic | Fact | What it means for your code |
|---|---|---|
| Balance is **stored** | The seeded `Balance` on each account is its current balance. Seeded transactions are history that is already counted (they do not add up to the balance). | Every approved money movement updates `Account.Balance` in the same `SaveChangesAsync()` as its Transaction. Pending deposits do NOT change Balance until an admin approves them. **If `Account.cs` has no stored balance property, stop and tell the user before doing any money task.** |
| Investment account balance | For investment (`Stock`) accounts, `Balance` is the **cash-value portion**. | Stock value = remaining shares × current price. Total portfolio value = Balance + stock value. |
| Seed amount signs are inconsistent | Seeded transfers are signed (-1200 out, +1200 in). Seeded Withdraw and Fee rows are sometimes positive, sometimes negative. | Never decide direction from the sign alone. Use `Transaction.IsMoneyOut` and `Transaction.SignedAmount` (calculated properties on the model). |
| Enum members came from the seed (verified in `Models/`) | AccountType {Checking, Savings, IRA, **Stock**}, TransactionType {Deposit, **Withdraw**, Transfer, Fee}, DisputeStatus written with explicit numbers: Submitted = 0, Rejected = 2, Adjusted = 3 (**1 is unused, reserved for Accepted**). ApprovalStatus {Pending, Approved, Rejected}. | The spec/ERD guide also need TransactionType **Bonus** and DisputeStatus **Accepted**. See OD3. Never rename existing enum members (seeding uses them). Use `[Display(Name = "Withdrawal")]` if you want a friendlier label. |
| Models already verified | `Account.ApprovalStatus` is **nullable** (null = no approval needed; seed sets Approved only on Stock accounts). `Transaction.ApprovalStatus` is Approved for all 28 seed rows. `IsActive`, `LinkedTransactionID`, `Birthday` (nullable), `StockHolding.PurchaseTransaction/FeeTransaction`, and `StockHolding.SharesRemaining` (calculated; needs `StockSales` included) all exist. The seed links transfer pairs 4/5, 8/9, 11/12 in both directions. `Transaction.TransactionDate` is `DateTime?`. | Don't re-audit these; just use them. New non-investment accounts get `ApprovalStatus = null`, matching the seed. |
| Roles | Exactly `Customer`, `Employee`, `Admin`. Capitalization matters because role checks compare text. | Admins have every employee ability, so employee pages use `[Authorize(Roles = "Employee,Admin")]`. |
| Numbers shown to users | `TransactionID` is the transaction number. `AppUser.Id` is the customer number (unless AppUser has a dedicated number property). `AccountID` is internal; users see `AccountNumber`. | |
| Account numbers | `long`, 10 digits, first 2290000001, next = highest existing + 1 (seed ends at 2290000028). | 2,290,000,001 is bigger than the largest `int` (2,147,483,647). |
| Seed counts (must be exact at grading) | 51 customers, 22 employees, 28 accounts, 21 stocks, 28 transactions, 8 stock purchases (StockHoldings), 3 disputes, plus the Identity roles. | §7.5 checks these before submission. |

**Seed exceptions (the seed scored 100; never rewrite old rows or validate them against the new rules).**
- Seed tx 7 is an IRA deposit dated in the past (OD2 applies only to new records); seed tx 3 is an Approved $6,000 deposit (D1 applies only to new deposits).
- Seed dispute on tx 7 is `Adjusted` but the transaction amount and description are unchanged (D14 applies only to new resolutions).
- Every seeded dispute has `ResolvedByUserID = null`. Detail views must null-check the resolving admin (L2, H5) and show nothing instead of crashing.
- Seed fee and transfer descriptions use tickers and no "account" word (`Fee: AAPL`, `Transfer to 2290000021`); D21 copies that style for new rows.

### 3.2 Decisions (follow these exactly)

| ID | Rule | Source |
|---|---|---|
| D1 | **Large deposits:** any deposit of **$5,000 or more** (including an initial deposit when opening an account) is saved as a Deposit transaction with approval status **Pending**. It does not change `Balance`. Admin approves → status Approved and `Balance += amount`. Admin rejects → status Rejected, balance unchanged. Email the customer either way. Rejection comment is optional. Deposits under $5,000 are Approved immediately. | Spec; Q3, Q4, Q7, Q20, Q21 |
| D2 | **Overdraft = rejection.** If a transaction would make any affected account's balance go below $0 (including fees), reject it: show an insufficient-funds message, email the customer explaining why, and save nothing (no transactions, no balance change, no overdraft fee). | Q2, Q5, Q9 |
| D3 | **Dates:** every transaction form has a date input that defaults to today (`DateTime.Today`). The date is for recordkeeping only; transactions are processed immediately (subject to admin approval for large deposits). Future dates are allowed. Past-date rules: see OD2. A stock sale date can never be earlier than the purchase date of any lot it sells from. | Q1, Q6, Q14, Q15, Q36, Q54 |
| D4 | **IRA ages are inclusive:** a customer can contribute if age ≤ 70. A distribution is qualified if age ≥ 65. Age = whole years as of today, from Birthday. | Q51 |
| D5 | **IRA contribution limit:** $5,000 total. Contributions = deposits (including the initial deposit) and transfers **into** the IRA, counting Approved **and Pending**, active only. Transfers out do not reduce the total. Don't filter by year (spec says only this year matters). Over the limit → show a descriptive error that states the remaining amount and offer three choices: **change the amount to the remaining amount automatically**, **edit the amount**, or **cancel**. If the remaining amount is $0, offer only edit/cancel. | Spec; Q52, Q53 |
| D6 | **IRA distributions** (withdrawals and transfers out of an IRA): qualified (age ≥ 65) → no fee, no limit beyond the balance. Unqualified → withdrawal amount max **$3,000**, plus a **$30 fee**. The customer must actively choose (no default): **add the fee on top** (account loses amount + $30) or **include the fee in the amount** (customer receives amount − $30; account loses amount). The fee is its own Transaction, type Fee, description `Fee: Unqualified IRA distribution`. | Spec; Q55; ERD guide |
| D7 | **Fees:** $10 per stock purchase (per transaction, not per share), $15 per stock sale, $30 per unqualified IRA distribution. Every fee is a separate Transaction of type Fee. Sale fee comes from the portfolio's cash; a sale is allowed if cash + sale proceeds ≥ $15 (record full proceeds as a Deposit and the fee separately). Purchase fee account: **always the investment account's cash** (OD1), even when another account funds the shares. | Spec; seed; Q46 |
| D8 | **Stock prices** come from a live web service. Every stock has a real ticker. If a price is unavailable, show "Current stock prices are temporarily unavailable. Please try again later." The site must not crash. No purchase or sale without a current price; a failed attempt changes nothing. On the portfolio page keep showing holdings, but show the price and every total that depends on it as "Unavailable". Never substitute $0 or show an old price as current. Use the price shown to the customer to record the trade; at confirmation still re-check funds, shares, and rules. | Spec; Q23, Q28, Q30, Q31, Q33 |
| D9 | **Balanced portfolio:** at least **2 different** ordinary stocks, at least 1 index fund, at least 1 mutual fund, counting only lots with remaining shares > 0. (Seed type names: `Ordinary`, `Index Fund`, `Mutual Fund`, `ETF`, `Futures`.) **Bonus** = 10% × (current stock value + cash balance) before the bonus, rounded to cents, posted to the portfolio cash as type Bonus, description `Balanced Portfolio Bonus`. Inactive investment accounts still get it if balanced. No limit on how often the admin runs it. | Spec; Q25, Q32, Q38 |
| D10 | **Investment accounts** need admin approval (Pending → Approved/Rejected) before any stock purchase. Pending applications show on the admin home page. One investment account and one IRA per customer (count every status except a Rejected investment application). Unlimited checking and savings. | Spec; Q37, Q44 |
| D11 | **Inactive (deactivated) bank account:** stays visible on the customer's home page labeled "Inactive". Balance and history stay intact. No deposits, withdrawals, transfers, stock trades, or renaming involving it. Only an admin can reactivate it. A pending deposit on it can still be approved or rejected. | Spec; Q56, Q57, Q58 |
| D12 | **Disabled customer profile:** can log in and view everything, but cannot change any account: no deposits, withdrawals, transfers, applying, renaming, buying/selling stock, or disputes (team process flow: view-only mode). They can still view and edit their own profile and password. Employees re-enable profiles; all data is preserved. | Spec; process flow |
| D13 | **Terminated employee/admin:** `IsActive = false`, blocked at login with a clear message. Rehire = reactivate the same user (never create a new one). | Spec; Q71 |
| D14 | **Disputes:** form fields comment, correct amount, and delete-request (Yes/No) are **all required**. New dispute status = Submitted; the customer can't edit it afterward. A customer can dispute only their own **active, Approved** transactions; not while a dispute on it is Submitted; never again after one is Accepted. After Rejected or Adjusted, a new dispute is a **new row** (no limit). Accepted → amount becomes the customer's correct amount; if delete was requested, set the transaction `IsActive = false` and reverse its effect on the balance. Adjusted → admin enters the new amount. Rejected → no change, no description prefix, email includes the admin's comment. A changed transaction's description gets `Dispute Accepted ` or `Dispute Adjusted ` in front, only once (replace an older prefix). If the transaction is half of a transfer, update the linked transaction and both balances too. Admin comment shows below the customer comment on the transaction detail page regardless of status; resolved disputes show the resolving admin's email. Email the customer on every resolution. The "message to all admins" is the dispute appearing on the admin home page and dispute list (in-system, not email). Statuses: Submitted, Accepted, Rejected, Adjusted. | Spec; Q78-Q88 |
| D15 | **Email** (subject always starts `Team 7: `) is sent when: an account is created; an admin approves or rejects a large deposit; a dispute is resolved; a transaction is rejected for insufficient funds (D2, including failed stock purchases and sales). There is **no forgot-password feature**; employees/admins reset customer passwords instead. | Spec; Q9, Q46, Q62 |
| D16 | **No deleting anything.** Inactive instead. | Spec |
| D17 | **Customer-facing pages show only the last 4 digits** of account numbers (`XXXXXX0003`), including dropdowns. Employee/admin pages show the full number. Stored transaction descriptions use the full number, exactly as the spec words them. | Spec |
| D18 | **Passwords** use the same Identity settings as HW4 (already in `Program.cs`). Don't change them; seeded passwords like `gazing` must keep working. | Q59 |
| D19 | **Validation** like the homeworks: ZIP = 5 digits, state = 2 letters, middle initial = 1 letter (optional), phone = 10 digits **with or without** common formatting (`1234567890`, `(123) 456-7890`, `123-456-7890`; no letters). Q65 says there is no required format, so don't reject a formatted number. Use `[RegularExpression]`, `[Required]`, `[StringLength]`, for example `^\(?\d{3}\)?[-. ]?\d{3}[-. ]?\d{4}$` for phone. | Q65 |
| D20 | **Description vs. Comments:** when the spec dictates wording (transfers, stock trades, fees, bonus, dispute prefix), the system writes `Description`. Customer-typed text goes in `Description` for plain deposits/withdrawals, and in `Comments` everywhere else. Both are optional for the customer. | Spec; ERD |
| D21 | **Wording for system descriptions** (new records; copy the style of the seed rows so old and new rows look alike): transfer out `Transfer to 2290000021`, transfer in `Transfer from 2290000022`, purchase withdrawal `Stock Purchase - Account 2290000024`, purchase fee `Fee: AAPL` (the **ticker**, as in the seed), sale fee `Fee for sale of AAPL`, bonus `Balanced Portfolio Bonus`, sale deposit = stock name, shares sold, purchase price(s), current price, total gain/loss. | Seed; spec |
| D22 | **Transfers** are immediate (no approval, even if ≥ $5,000), only between the customer's own active accounts (checking, savings, IRA, approved investment cash). Two Transfer transactions linked to each other through `LinkedTransactionID`. A confirmation page with Confirm/Cancel comes first. | Spec; Q15 |
| D23 | **Inactive transactions** (deleted by an accepted dispute) are hidden from transaction lists, searches, and counts, and never count toward balances or IRA totals. | Q82 |
| D24 | **Transaction search amount range** compares the absolute amount (`Math.Abs`), inclusive on both ends. Results show amounts from the account's point of view (signed). | Wireframe; spec |
| D25 | **Default account names:** `Longhorn Checking`, `Longhorn Savings`, `Longhorn IRA`, `Longhorn Investment`. Customers rename later. | Spec; wireframe |
| D26 | **Investment application:** initial deposit is optional (may be $0); checking, savings, and IRA require an initial deposit > $0. Initial deposit is "from an outside source", so any positive amount is valid (subject to D1 and D5). | Spec |
| D27 | **AI feature:** Option 1, the Dispute-Writing Assistant, is the team's **required** AI feature (Heidi, H4). Options 2 and 3 are extra credit (P7, L7) and start only after that person's core tasks pass their tests. | Spec; Q95, Q99 |

### 3.3 Team decisions on the conflicts (OD1-OD3)

**OD1, OD2, and OD3 are all DECIDED.** Tasks that cite an ID
below use the decision as written. Don't edit this file yourself unless the user asks.

- **OD1 (purchase fee): follow the seed.** The $10 fee is always a Fee transaction on the **investment
  account** (its cash), as in all 8 seeded purchases (seed tx 14 is on the stock account even though the
  AAPL shares were funded from checking). The funding account pays only shares × price. Two checks happen
  before anything is saved (D2): the funding account must cover shares × price, and the investment cash must
  cover $10. Fee description is `Fee: [TICKER]` (D21) and `StockHolding.FeeTransactionID` links it. This
  replaces the earlier "Q35 is final" decision, because the seed (graded 100) settled it.
- **OD2 (dates): decided as recommended.** Past dates are allowed for ordinary deposits, withdrawals, and
  transfers (Q6). Stock purchases and any IRA contribution (deposit or transfer into an IRA) must be
  today or later (Q36, Q54). Sales: not before the purchase date of any lot sold.
- **OD3 (enums): decided, add both.** `TransactionType.Bonus` (after `Fee`, L0 adds it when it first
  needs it) and `DisputeStatus.Accepted = 1` (H5 adds it). Existing members and numbers never change.
  Ask the user before each edit, as in §2.

Reference table (original reasoning):

| ID | Question | Conflict | Recommendation | Blocks |
|---|---|---|---|---|
| OD1 | Which account pays the **$10 purchase fee** when stock is bought with checking/savings money? | Q35 says the fee comes from whichever account funded the purchase. The spec text, ERD guide, wireframe, Q13, and the seed rows put the fee in the portfolio's cash. | **Decided: follow the seed.** Fee always on the investment account; funding account pays shares × price only; both must be affordable (D2). The earlier choice of Q35 was reversed because it contradicted seed tx 14. | P2, L7 |
| OD2 | Can customers enter **past dates**? | Q6 allows past, current, or future dates. Q36 says stock purchases are present-forward only. Q54 says "present onward" in an IRA answer. | Past dates allowed for normal deposits, withdrawals, and transfers. **Today or later** for stock purchases and any IRA contribution (deposit or transfer into an IRA). Sales: not before the purchase date of any lot sold. | L3, L5, P2, P3 |
| OD3 | Add the two missing enum members? | Verified in code: TransactionType has no `Bonus` and DisputeStatus has no `Accepted`. Both are required (spec; ERD guide lists Bonus and Accepted). `ApprovalStatus` on Account and Transaction already exists. | Yes. `TransactionType`: add `Bonus` after `Fee` (it becomes 4). `DisputeStatus`: add `Accepted = 1` (the free number between Submitted = 0 and Rejected = 2, so seeded rows keep their meaning). No migration is needed for adding enum members, but ask first. Owners: TransactionType → Lukas, DisputeStatus → Heidi. | P5, H5, L0 |

### 3.4 Seeded logins for manual testing (from the seed spreadsheet)

| Who | Email / password | Useful for |
|---|---|---|
| Customer, no accounts | `fd@aool.com` / `666666` | "Must apply first" gate (S4/S5) |
| Christopher Baker, 35 | `cbaker@freezing.co.uk` / `gazing` | Checking 2290000021, Savings ...22, IRA ...23 (contributions $1,500 → $3,500 left), investment ...24 (AAPL, GME, FLCEX → **unbalanced**, no index fund). Disputes on tx 10 (Submitted), 7 (Adjusted), 14 (Rejected). Unqualified IRA distribution. |
| Michelle Banks | `mb@aool.com` / `banquet` | Investment 2290000009: AAPL ×2 lots, GOOG, SPY, FLCEX → **balanced** (bonus test) |
| Charles "C-dawg" Haley | `chaley@thug.com` / `region` | Checking 2290000025 balance $4.04 → overdraft rejection + email |
| Jennifer MacLeod, 61 | `mackcloud@pimpdaddy.com` / `cloudyday` | IRA 2290000013 → unqualified distribution ($3,000 max + $30 fee) |
| Kelly Nelson, exactly 70 | `nelson.Kelly@aool.com` / `orange` | Can still contribute to an IRA (inclusive). Empty investment account 2290000011 |
| Victoria Lawrence, 65 | `victoria@aool.com` / `nothing` | Qualified distribution (needs a test IRA → re-seed afterward) |
| Shan Dixon, 96 | `Dixon@aool.com` / `mailbox` | Can't contribute to an IRA (over 70) |
| Employee | `t.jacobs@longhornbank.neet` / `society` | Employee pages |
| Admin | `a.taylor@longhornbank.neet` / `nostalgic` | Admin pages |

Anything that adds records (deposits, transfers, purchases, bonus runs, disputes, new users) changes
the graded data. Test freely, then the team re-seeds before submission (§7.5).

---

## 4. Coding conventions: match the course slides and homework

### 4.1 The golden rule

The students must recognize every line as something they have seen in the slides, HW1-HW6, the
Identity Template, or the RelationalDataDemo repo. Before writing a new kind of code, find the closest
example below (or in the existing project) and copy its shape.

If a requirement truly needs something that was never shown in class, use the simplest version, put
a comment directly above it that starts with `// NOT FROM CLASS:` and explains it in one plain sentence,
and list it in your phase summary. Known cases are already marked in this section.

`[ProjectName]` below means the real project namespace from the .csproj, which is **`Group7LonghornBank`**
(models are `Group7LonghornBank.Models`, seeding is `Group7LonghornBank.Seeding`). Never type `[ProjectName]`
literally and never invent a namespace.

### 4.2 Folders, names, and files (Deck 02, HW1, HW4, HW6)

- `Controllers/` - plural name + `Controller` (`TransactionsController`). Views go in `Views/<ControllerName>/<ActionName>.cshtml`.
- `Models/` - one class per file, namespace `[ProjectName].Models`.
- `Models/ViewModels/` - view models. **Namespace is `[ProjectName].Models`** (HW4 rule) so views find them.
- `DAL/AppDbContext.cs` - the only DbContext. No DbSet for view models or AppUser.
- `Services/` - classes that call outside systems (Gemini, email, stock prices), registered in `Program.cs` (HW6 pattern).
- `Utilities/` - only the template's `AddUser.cs`. **Do not add helper classes here** (see "Where business rules live" below).

**Where business rules live (team convention; follow it for all new code).**

| Kind of rule | Where it goes | Example |
|---|---|---|
| Looks at one Account, Transaction, or StockHolding (formatting, signs, limits, "can this be used") | A **calculated (get-only) property or small method on the model**, like `RegistrationSubtotal` from class. No migration. Constants (ALL_CAPS `const`) go on the model too. | `Account.MaskedNumber`, `Account.CanUse`, `Account.WouldOverdraw(decTotalOut)`, `Account.IraContributions`, `Account.RemainingIraContribution` (needs `.Include(a => a.Transactions)`), `Transaction.IsMoneyOut`, `Transaction.SignedAmount`, `Account.IsBalanced`, `Account.TotalFees`, `Account.GetStockValue(quotes)`, `StockHolding.SharesRemaining` |
| Looks at one AppUser | A calculated property on `AppUser` | `AppUser.Age`, `AppUser.CanContributeToIra`, `AppUser.IsQualifiedForIraDistribution` (a disabled profile is just `IsActive == false`) |
| Needs the database or an email service | A **private method in the controller that uses it** (an `Async` method taking what it needs) | `GetNextAccountNumberAsync`, `HasAnyAccountAsync` (BankAccountsController); `SendInsufficientFundsEmailAsync` (TransactionsController); `LoadPortfolioAsync` (PortfolioController) |

Adding a get-only property or constant to a model needs no migration, so the rule's owner may do it under their author marker even though the model belongs to someone else (§6). Anything stored or mapped still needs approval. `Utilities/` keeps only `AddUser.cs`; there is no `UserRules` or `PortfolioRules`.
- `Views/Shared/` - `_Layout.cshtml`, `Error.cshtml`, `Success.cshtml`.

### 4.3 Header comment and comments (HW2 programming standards)

Every new controller, model addition, service, and view model starts with the HW2 header block:

```csharp
//Name: Lukas Ronningen
//Date: 12/01/2026
//Description: Deposits, withdrawals, transfers, and transaction history (Longhorn Bank, Team 7)
```

Comment generously ("a sprinkling of green text"). Put a comment above each logical block, and tie
every business rule to its source so the team can defend it:

```csharp
//Spec + Q&A #3: deposits of $5,000 or more must wait for admin approval
if (decAmount >= Account.LARGE_DEPOSIT_LIMIT)
```

Use white space between logical blocks and consistent indentation.

**Author marker (required on every piece of code you write).** The team member from §0 must be
identifiable from the code itself. Put a marker comment with their name in capital letters directly
above **every class, method (action), view section, and other block of code you write or change on
their behalf**, and one at the top of every new file under the HW2 header. Names: `SADIEN`, `LUKAS`,
`PRESTON`, `HEIDI`.

```csharp
//--LUKAS--
// GET: Transactions/Deposit
[Authorize(Roles = "Customer")]
public async Task<IActionResult> Deposit(int? accountId)
{
    //...
}
```

```cshtml
@* --HEIDI-- *@
<div class="form-group">
    ...
</div>
```

- Use `//--NAME--` in `.cs` files and `@* --NAME-- *@` in `.cshtml` files (a Razor comment, so it never
  appears in the page). For CSS use `/* --NAME-- */`.
- Marker goes **above** the block it covers. A marker covers everything until the next marker or the end
  of the file, so add a new marker whenever code from a different person follows.
- When you add code inside a file someone else owns (only allowed for the exceptions in §2, §5.4, and the
  OD3 enum edits), the marker carries the name of the person you are working for, not the file's owner.
  Example: `//--HEIDI--` above the `Accepted = 1` line you add to `DisputeStatus.cs`.
- Never add a marker for a different person than the one you are working for, and never remove or change
  an existing marker. Existing Phase 1 and template code has no marker; leave it that way.
- Code needed by more than one person (shared helpers in §5.2) is marked with the owner who writes it.
- List the markers you added in the "files created or changed" part of each phase summary (§0 step 6).

### 4.4 Variables and types (Deck 03, Deck 04, HW2)

- Simple local variables get a type prefix: `strDescription`, `intShares`, `lngAccountNumber`,
  `decAmount`, `datToday`, `bolIsQualified`.
- Objects are named after their class, starting lowercase: `Account account`, `Transaction transaction`,
  `AppUser user`, `List<Account> accounts`.
- Use explicit types (`Account account = ...`). Use `var` only for a LINQ query
  (`var query = from t in _context.Transactions select t;`), exactly as in the Search slides.
- Constants are ALL_CAPS (`TAX_RATE` in HW5): `public const Decimal SALE_FEE = 15m;`
- Decimal literals need the `m` suffix: `5000m` (Deck 03: "Why is there a little m?").
- Conversions use `Convert.ToDecimal(...)`, `Convert.ToInt32(...)`, `.ToString()`, `.ToString("C")`.
- `Decimal`/`decimal`, `String`/`string`, `Int32`/`int` all appear in class. Match the style already used
  in the file you're editing; in a new file, match the Phase 1 model files.
- Don't use newer C# features the class didn't show: records, tuples, `switch` expressions, pattern
  matching (`is not null`), primary constructors, extension methods, `dynamic`. Plain `if`/`else`,
  classic `switch`, `foreach`, and LINQ `Where`/`OrderBy`/`Sum`/`Count`/`Any`/`FirstOrDefault` are fine.

### 4.5 Models (Deck 04, Deck 08, Relational Data I & II, HW4, HW5)

The Phase 1 models already exist. **Don't replace them.** This shows the shape new code must match:

```csharp
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace [ProjectName].Models
{
    public class Account
    {
        //primary key named <ClassName>ID, so EF Core recognizes it
        public Int32 AccountID { get; set; }

        //long because 2,290,000,001 is bigger than the largest int
        [Display(Name = "Account Number")]
        public Int64 AccountNumber { get; set; }

        [Required(ErrorMessage = "Please enter an account name.")]
        [Display(Name = "Account Name")]
        public String AccountName { get; set; } = "";

        [Display(Name = "Balance")]
        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:C}")]
        public Decimal Balance { get; set; }

        //navigation properties: a reference on the "one" side, an initialized List on the "many" side
        public AppUser User { get; set; } = null!;
        public List<Transaction> Transactions { get; set; } = new List<Transaction>();
    }
}
```

Annotation cheat sheet (all from class):
`[Required(ErrorMessage = "...")]`, `[Display(Name = "...")]`, `[StringLength(1)]`, `[Range(1, 1000000)]`,
`[RegularExpression(@"^\d{5}$", ErrorMessage = "ZIP code must be 5 digits.")]`, `[EmailAddress]`,
`[DataType(DataType.Date)]`, `[DataType(DataType.Password)]`, `[Compare("NewPassword")]`,
money: `[Column(TypeName = "decimal(18,2)")]` + `[DisplayFormat(DataFormatString = "{0:C}")]`,
dates: `[DisplayFormat(DataFormatString = "{0:MM/dd/yyyy}")]`.

**Calculated (get-only) properties** - not stored, so no migration (Relational Data II `RegistrationSubtotal`,
HW5 order totals). They only work when the controller loaded the related data with `.Include()`:

```csharp
//Calculated, not stored, so it needs no migration (like RegistrationSubtotal in the Relational Data II slides).
//The controller must load Transactions with .Include(a => a.Transactions) first.
[Display(Name = "Pending Deposits")]
[DisplayFormat(DataFormatString = "{0:C}")]
public Decimal PendingDeposits
{
    get { return Transactions.Where(t => t.ApprovalStatus == ApprovalStatus.Pending && t.IsActive == true).Sum(t => t.Amount); }
}
```

**Enums** for fixed lists admins can't change (Deck 04, HW2, HW4). New enums go in their own file in `Models/`:

```csharp
namespace [ProjectName].Models
{
    //the customer's choice for the $30 unqualified IRA fee (spec: IRA distributions)
    public enum FeeOption { AddFeeOnTop, IncludeFeeInAmount }
}
```

### 4.6 View models (Search slides, HW4, Exam 2 review)

A view model holds exactly what one page needs: form inputs, search criteria, or data from several
entities. It has no DbSet and no table. Use nullable types (`Decimal?`, `DateTime?`, `TransactionType?`)
for optional criteria so blank means "skip this filter", and `Boolean?` with `[Required]` for a required
Yes/No choice (HW1 `WillAttend` pattern).

```csharp
//Name: Lukas Ronningen
//Date: 12/01/2026
//Description: Search criteria for one account's transactions

using System.ComponentModel.DataAnnotations;

//View models live in Models/ViewModels but use the Models namespace (HW4 rule)
namespace [ProjectName].Models
{
    public class TransactionSearchViewModel
    {
        //which account we are searching (carried in a hidden field)
        public Int32 AccountID { get; set; }

        [Display(Name = "Description")]
        public String? SearchDescription { get; set; }

        //null means "All Types"
        [Display(Name = "Transaction Type")]
        public TransactionType? SelectedType { get; set; }

        [Display(Name = "Amount From")]
        [Range(0, 1000000000, ErrorMessage = "Amount must be a positive number.")]
        public Decimal? AmountFrom { get; set; }

        [Display(Name = "Amount To")]
        [Range(0, 1000000000, ErrorMessage = "Amount must be a positive number.")]
        public Decimal? AmountTo { get; set; }

        [Display(Name = "Transaction Number")]
        public Int32? TransactionNumber { get; set; }

        [Display(Name = "Date From")]
        [DataType(DataType.Date)]
        public DateTime? DateFrom { get; set; }

        [Display(Name = "Date To")]
        [DataType(DataType.Date)]
        public DateTime? DateTo { get; set; }

        [Display(Name = "Sort By")]
        public String SortBy { get; set; } = "Date";

        [Display(Name = "Direction")]
        public String SortDirection { get; set; } = "Descending";
    }
}
```

### 4.7 Controllers (Deck 10, HW4, HW5, scaffolded style)

**Skeleton.** `private readonly` fields injected through the constructor, `async` actions, `[Authorize]`:

```csharp
//Name: Lukas Ronningen
//Date: 12/01/2026
//Description: Deposits, withdrawals, transfers, and transaction history (Longhorn Bank, Team 7)

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using [ProjectName].DAL;
using [ProjectName].Models;
using [ProjectName].Services;

namespace [ProjectName].Controllers
{
    //only logged-in users; individual actions narrow this down by role
    [Authorize]
    public class TransactionsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailService _emailService;

        public TransactionsController(AppDbContext context, UserManager<AppUser> userManager, IEmailService emailService)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
        }
    }
}
```

**Authorization attributes** (Deck 10): `[Authorize]`, `[Authorize(Roles = "Customer")]`,
`[Authorize(Roles = "Employee,Admin")]`, `[Authorize(Roles = "Admin")]`, `[AllowAnonymous]`.
An attribute on an action overrides the one on the controller. Hiding a button is never enough:
the action itself must have the right attribute (HW4, HW6).

**The current user** (HW5, RelationalDataDemo):

```csharp
//find the logged-in user; the email is the username
AppUser user = await _userManager.FindByNameAsync(User.Identity.Name);
```

**Two null checks, then an ownership check** (Exam 2 review guide, Identity slides "Show orders for a customer"):

```csharp
// GET: Transactions/Details/5
public async Task<IActionResult> Details(int? id)
{
    //no id in the URL
    if (id == null)
    {
        return View("Error", new String[] { "Please specify a transaction to view." });
    }

    //load the transaction with its account, the account's owner, and its disputes
    Transaction transaction = await _context.Transactions
                                    .Include(t => t.Account).ThenInclude(a => a.User)
                                    .Include(t => t.Disputes)
                                    .FirstOrDefaultAsync(t => t.TransactionID == id);

    //id doesn't match a record
    if (transaction == null)
    {
        return View("Error", new String[] { "This transaction does not exist in the database." });
    }

    //customers may only see their own transactions; employees and admins may see any
    if (User.IsInRole("Customer") && transaction.Account.User.UserName != User.Identity.Name)
    {
        return View("Error", new String[] { "You are not authorized to view this transaction." });
    }

    return View(transaction);
}
```

**GET/POST pair with validation** (HW1, HW2, Deck 04). Rebuild every dropdown before returning the view
again, or the page crashes (Exam 2 review: "options must be available whenever the form is displayed again"):

```csharp
// GET: Transactions/Deposit
[Authorize(Roles = "Customer")]
public async Task<IActionResult> Deposit(int? accountId)
{
    DepositViewModel dvm = new DepositViewModel();

    //Spec: the date defaults to today
    dvm.TransactionDate = DateTime.Today;

    //preselect the account if the customer came from a link on their home page
    if (accountId != null)
    {
        dvm.AccountID = accountId.Value;
    }

    ViewBag.AllAccounts = await GetCustomerAccountsSelectList(User.Identity.Name);
    return View(dvm);
}

// POST: Transactions/Deposit
[HttpPost]
[ValidateAntiForgeryToken]
[Authorize(Roles = "Customer")]
public async Task<IActionResult> Deposit(DepositViewModel dvm)
{
    //data annotation problems (missing amount, bad date, etc.)
    if (ModelState.IsValid == false)
    {
        ViewBag.AllAccounts = await GetCustomerAccountsSelectList(User.Identity.Name);
        return View(dvm);
    }

    //Spec: deposits cannot be negative or zero
    if (dvm.Amount <= 0)
    {
        ViewBag.ErrorMessage = "Deposits must be greater than $0.00.";
        ViewBag.AllAccounts = await GetCustomerAccountsSelectList(User.Identity.Name);
        return View(dvm);
    }

    //...more rules, then save (see 4.13)
}
```

Business-rule errors go in `ViewBag.ErrorMessage` (Search slides: "ViewBag is useful for error and
success messages"). Show them at the top of the form (see 4.10).

**Route values and redirects** (Relational Data I, HW5, Exam 2 review). The `asp-route-` suffix must match
the action's parameter name:

```csharp
return RedirectToAction("AccountDetail", "Transactions", new { id = account.AccountID });
return RedirectToAction("Create", "Disputes", new { transactionId = transaction.TransactionID });
```

**Confirmation that lands on another page:** pass a short message as a route value and show it:

```csharp
//after a sale, go back to the portfolio and show the confirmation there
return RedirectToAction("Details", "Portfolio", new { id = portfolio.AccountID, message = "Your sale was completed." });

// GET: Portfolio/Details/5
public async Task<IActionResult> Details(int? id, String message)
{
    ViewBag.Message = message;
    //...
}
```

**Standalone confirmation:** return the shared Success view (it mirrors the template's Error view):

```csharp
return View("Success", new String[] { "Your deposit of " + decAmount.ToString("C") + " was added to " + account.MaskedNumber + "." });
```

### 4.8 LINQ search (Search slides, HW4 movie search)

Start with the DbSet, add a `Where` for each criterion that was filled in, sort, then `ToListAsync()`.
Record counts go in the ViewBag (HW4: "Displaying X of Y"). The Y value is counted from the database,
never hard-coded.

```csharp
// GET: Transactions/DisplaySearchResults
public async Task<IActionResult> DisplaySearchResults(TransactionSearchViewModel svm)
{
    //...null check, load the account, ownership check (4.7)...

    //start with every active transaction for this account
    var query = from t in _context.Transactions
                where t.Account.AccountID == svm.AccountID && t.IsActive == true
                select t;

    //text: skip the filter when the box is blank
    if (String.IsNullOrEmpty(svm.SearchDescription) == false)
    {
        query = query.Where(t => t.Description.Contains(svm.SearchDescription));
    }

    //dropdown: null means "All Types"
    if (svm.SelectedType != null)
    {
        query = query.Where(t => t.TransactionType == svm.SelectedType);
    }

    //numbers: nullable, so check HasValue; D24 compares the absolute amount
    if (svm.AmountFrom.HasValue)
    {
        query = query.Where(t => Math.Abs(t.Amount) >= svm.AmountFrom.Value);
    }

    //dates: "to" includes the whole day
    if (svm.DateTo.HasValue)
    {
        query = query.Where(t => t.TransactionDate < svm.DateTo.Value.AddDays(1));
    }

    //...the other criteria the same way...

    //sorting chosen on the search page
    if (svm.SortBy == "Amount" && svm.SortDirection == "Ascending")
    {
        query = query.OrderBy(t => t.Amount);
    }
    else if (svm.SortBy == "Amount")
    {
        query = query.OrderByDescending(t => t.Amount);
    }
    //...one pair per sort field...

    List<Transaction> selectedTransactions = await query.ToListAsync();

    //record counts for "Displaying X of Y Transactions"
    ViewBag.AllTransactions = await _context.Transactions.CountAsync(t => t.Account.AccountID == svm.AccountID && t.IsActive == true);
    ViewBag.SelectedTransactions = selectedTransactions.Count;

    //reuse the account detail page to show the results (HW4 pattern)
    //...build the AccountDetailViewModel...
    return View("AccountDetail", advm);
}
```

### 4.9 Dropdowns (Search slides, HW4, HW5)

**SelectList from the database** with a helper method stored in the ViewBag (Search slides `GetAllMonthsSelectList`):

```csharp
//builds the account dropdown for transfers/deposits: name, masked number, balance (spec: Transfers)
private async Task<SelectList> GetCustomerAccountsSelectList(String strUserName)
{
    //D11: only active accounts can be used to move money
    List<Account> accountList = await _context.Accounts
                                    .Where(a => a.User.UserName == strUserName && a.IsActive == true)
                                    .OrderBy(a => a.AccountNumber)
                                    .ToListAsync();

    //AccountID is the value; DropdownText is a calculated property on Account (S0)
    SelectList accountSelectList = new SelectList(accountList, "AccountID", "DropdownText");
    return accountSelectList;
}
```

In the view (Search slides):

```cshtml
<div class="form-group">
    <label asp-for="AccountID" class="control-label"></label>
    @Html.DropDownListFor(model => model.AccountID, (SelectList)ViewBag.AllAccounts, "Select an account", new { @class = "form-control" })
    <span asp-validation-for="AccountID" class="text-danger"></span>
</div>
```

**Enum dropdown with an "All" option** (HW4 MPAA rating dropdown):

```cshtml
<select asp-for="SelectedType" asp-items="Html.GetEnumSelectList<TransactionType>()" class="form-control">
    <option value="">All Types</option>
</select>
```

**Fixed choices** (sort field, Yes/No): a plain `<select>` with `<option>` tags (HW1) or radio buttons:

```cshtml
<div class="form-check">
    <input class="form-check-input" type="radio" asp-for="FeeOption" value="AddFeeOnTop" id="feeTop" />
    <label class="form-check-label" for="feeTop">Add the $30 fee on top (account is charged amount + $30)</label>
</div>
<div class="form-check">
    <input class="form-check-input" type="radio" asp-for="FeeOption" value="IncludeFeeInAmount" id="feeIncluded" />
    <label class="form-check-label" for="feeIncluded">Include the $30 fee in the amount (you receive amount - $30)</label>
</div>
```

### 4.10 Views (scaffolded style, Bootstrap, Deck 02, HW1, Relational Data II)

- Start from a scaffolded view when possible (List, Details, Create, Edit templates), then remove what
  shouldn't be shown and add navigation properties by hand (scaffolding skips them).
- `@model ...` on line 1, `ViewData["Title"]`, Bootstrap classes only (`table`, `form-group`,
  `form-control`, `btn btn-primary`, `alert alert-danger`, `row`, `col-md-6`).
- Wrap every table in `<div class="table-responsive">` (HW3 mobile checklist).
- Money: `@Html.DisplayFor(...)` with `{0:C}` on the property, or `@Model.Balance.ToString("C")`.

**Form** (scaffolded Create view):

```cshtml
@model [ProjectName].Models.DepositViewModel

@{
    ViewData["Title"] = "Make a Deposit";
}

<h2>Make a Deposit</h2>
<hr />

@if (ViewBag.ErrorMessage != null)
{
    <div class="alert alert-danger">@ViewBag.ErrorMessage</div>
}

<div class="row">
    <div class="col-md-6">
        <form asp-action="Deposit" method="post">
            <div asp-validation-summary="ModelOnly" class="text-danger"></div>
            <div class="form-group">
                <label asp-for="Amount" class="control-label"></label>
                <input asp-for="Amount" class="form-control" />
                <span asp-validation-for="Amount" class="text-danger"></span>
            </div>
            <div class="form-group">
                <label asp-for="TransactionDate" class="control-label"></label>
                <input asp-for="TransactionDate" type="date" class="form-control" />
                <span asp-validation-for="TransactionDate" class="text-danger"></span>
            </div>
            <div class="form-group mt-3">
                <input type="submit" value="Submit Deposit" class="btn btn-primary" />
            </div>
        </form>
    </div>
</div>

<div>
    <a asp-controller="BankAccounts" asp-action="Index">Back to My Accounts</a>
</div>

@section Scripts {
    @{await Html.RenderPartialAsync("_ValidationScriptsPartial");}
}
```

**List** (scaffolded List view + HW4 record count + link with a route value):

```cshtml
<p>Displaying @ViewBag.SelectedTransactions of @ViewBag.AllTransactions Transactions</p>

<div class="table-responsive">
    <table class="table">
        <thead>
            <tr>
                <th>Transaction Number</th>
                <th>Type</th>
                <th>Description</th>
                <th>Amount</th>
                <th>Date</th>
            </tr>
        </thead>
        <tbody>
            @foreach (Transaction item in Model.Transactions)
            {
                <tr>
                    <td><a asp-action="Details" asp-route-id="@item.TransactionID">@item.TransactionID - View</a></td>
                    <td>@Html.DisplayFor(modelItem => item.TransactionType)</td>
                    <td>@Html.DisplayFor(modelItem => item.Description)</td>
                    <td>@item.SignedAmount.ToString("C")</td>
                    <td>@Html.DisplayFor(modelItem => item.TransactionDate)</td>
                </tr>
            }
        </tbody>
    </table>
</div>
```

(Calculated model properties need no `using`, because views already import the Models namespace.)

**Details** (scaffolded Details view with `<dl>`; "one" side of a relationship with Object.Property notation):

```cshtml
<dl class="row">
    <dt class="col-sm-3">@Html.DisplayNameFor(model => model.Amount)</dt>
    <dd class="col-sm-9">@Html.DisplayFor(model => model.Amount)</dd>
    <dt class="col-sm-3">Account</dt>
    <dd class="col-sm-9">@Model.Account.AccountName (@Model.Account.MaskedNumber)</dd>
</dl>
```

**"Many" side** needs a loop and a table (Relational Data II "Courses on this Registration").

**Hidden fields** keep an ID across a POST (HW5). The controller must still re-check that the record
exists and that this user may use it, because users can change hidden fields:

```cshtml
<input type="hidden" asp-for="AccountID" />
@Html.HiddenFor(model => model.FromAccountID)
```

**Show/hide by role or sign-in** (Deck 10, HW4):

```cshtml
@if (User.IsInRole("Admin"))
{
    <a asp-controller="Stocks" asp-action="Create" class="btn btn-success">Add Security</a>
}
```

### 4.11 Two-step confirm pages (transfers, stock sales, IRA over-limit choices)

1. `GET Action` shows the form.
2. `POST Action` checks every rule. If something fails, return the form with `ViewBag.ErrorMessage`.
   If everything passes, `return View("ConfirmX", vm);`: a page that shows every detail
   (accounts, amount, fees, totals, balances after) with the values in hidden fields, a **Confirm** submit
   button, and a **Cancel** link back to the form or home page. Nothing is saved yet.
3. `POST ConfirmX` receives the same view model, **re-checks every rule** (balances may have changed and
   hidden fields can be edited), then saves and shows the confirmation.

### 4.12 Identity (Deck 10, HW4, template)

- Read `AccountController`, `RoleAdminController`, and `Seeding/SeedUsers.cs` before touching users.
  Copy their patterns (`IdentityResult`, error loops, `AddToRoleAsync`).
- Create a user: `IdentityResult result = await _userManager.CreateAsync(newUser, strPassword);`
  then `if (result.Succeeded) { await _userManager.AddToRoleAsync(newUser, "Customer"); }`,
  otherwise show `result.Errors` the same way the template's Register action does.
- Update: change properties, then `await _userManager.UpdateAsync(user);`
- Change own password: `await _userManager.ChangePasswordAsync(user, strOldPassword, strNewPassword);`
- Reset someone else's password without the old one:
  ```csharp
  // NOT FROM CLASS: Identity has no "set password" method, so remove the old one and add the new one.
  await _userManager.RemovePasswordAsync(user);
  IdentityResult result = await _userManager.AddPasswordAsync(user, strNewPassword);
  ```
- Role checks: `User.IsInRole("Admin")` for the logged-in user; `await _userManager.IsInRoleAsync(user, "Employee")` for another user.
- List users in a role: `IList<AppUser> customers = await _userManager.GetUsersInRoleAsync("Customer");`
  (a UserManager method like the ones on the Identity slides).

### 4.13 Saving: all-or-nothing (spec: "no balance change" on failure)

1. **Check every rule before you `Add` anything.** If a rule fails, return the view; nothing is saved.
2. Add everything, update stored balances, then call `await _context.SaveChangesAsync();` **once**.
   EF Core saves everything in one call together, so it all succeeds or all fails.
3. Set relationships through navigation properties so EF Core fills in the foreign keys:
   ```csharp
   //HW5 pattern: set the navigation property, not the ID
   transaction.Account = account;
   holding.PurchaseTransaction = purchaseWithdrawal;
   holding.FeeTransaction = purchaseFee;
   ```
4. Exception: the two halves of a transfer point at each other (`LinkedTransactionID` on both), so they
   need two saves. Wrap them so both happen or neither does:
   ```csharp
   // NOT FROM CLASS: a database transaction makes the two saves all-or-nothing.
   using (var dbTransaction = await _context.Database.BeginTransactionAsync())
   {
       _context.Transactions.Add(outgoing);
       _context.Transactions.Add(incoming);
       await _context.SaveChangesAsync();

       //now both have IDs, so link them to each other
       outgoing.LinkedTransactionID = incoming.TransactionID;
       incoming.LinkedTransactionID = outgoing.TransactionID;
       await _context.SaveChangesAsync();

       await dbTransaction.CommitAsync();
   }
   ```

### 4.14 Services: Gemini, stock prices, email (HW6, AI Integration slides, HW3 web API)

All three follow the HW6 pattern: an interface + a class in `Services/`, registered in `Program.cs`,
injected into controllers, keys read from configuration (`_config["Gemini:ApiKey"]`), never hard-coded.

- **Gemini:** copy `IGeminiService.cs` and `GeminiService.cs` from a team member's HW6 project (the
  Canvas download) and fix the namespace. **Do not write a new Gemini client.**
- **Stock prices:** `IStockPriceService` / `StockPriceService`, shaped like `GeminiService` (HttpClient +
  IConfiguration, `async`, deserialize JSON into a small class as in the JSON/Web API slides).
- **Email:** `IEmailService` / `EmailService` (code in H0).

Calling a service from a controller (AI Integration slide "Calling Gemini from C#"). Every outside call
sits inside try/catch, and a failure shows a friendly message and keeps the user's input (HW6 Step 5):

```csharp
String strReply = "";
try
{
    strReply = await _ai.GetResponseAsync(strPrompt);
}
catch (Exception ex)
{
    //slide example message; the technical details are for the developer only
    Console.WriteLine("Gemini error: " + ex.Message);
    ViewBag.AiError = "We couldn't generate a draft right now. Your text has been saved on this page. Please try again or write the dispute yourself.";
    return View("Create", dcvm);
}

//an empty or blocked answer is also a failure
if (String.IsNullOrWhiteSpace(strReply))
{
    ViewBag.AiError = "No draft was generated. Please revise your description and try again.";
    return View("Create", dcvm);
}
```

### 4.15 JavaScript (Deck 05): small and only where it helps

Allowed: stop double clicks on Confirm buttons and show a "please wait" message (AI slides: "discourage
repeated clicks while waiting"). Nothing that replaces a server-side check.

```cshtml
<form asp-action="ConfirmTransfer" method="post" onsubmit="document.getElementById('btnConfirm').disabled = true;">
    ...
    <input type="submit" id="btnConfirm" value="Confirm Transfer" class="btn btn-success" />
</form>
```

### 4.16 Don't

- Add repository layers, AutoMapper, MediatR, Razor Pages, Minimal APIs, Blazor, React, or Dapper.
  The only service classes are the three in §4.14.
- Write raw SQL or stored procedures.
- Use `HasData` for anything, or Fluent API (except the existing delete-behavior loop from Phase 1).
- Add a `DbSet<AppUser>` (it's inherited as `Users`) or a DbSet for a view model.
- Use TempData, Session, AJAX/`fetch()` for core features, custom middleware, or action filters.
  Use route values, ViewBag, hidden fields, and the Success/Error views instead.
- Create Delete actions or views. Change seed data or seeding classes.
- Put an API key, password, or connection string anywhere in code or views.

---

## 5. Shared contracts (everyone codes against these exact names)

These names are fixed so four people can build in parallel without editing each other's files.
If Phase 1 already created a controller for one of these entities under a different name, keep the
existing name, tell the user, and ask them to update this table.

### 5.1 Route map (every page, its owner, and who may see it)

Parameter names matter: `asp-route-id` → `id`, `asp-route-accountId` → `accountId`,
`asp-route-transactionId` → `transactionId`.

| Page | Controller / Action (method) | Parameters | Roles | Owner · Task |
|---|---|---|---|---|
| Welcome page (signed-in users are redirected to their role's home) | Home / Index | - | anyone | Sadien · S0, S1 |
| Register (create customer profile) | Account / Register (GET, POST) | - | anonymous | Sadien · S2 |
| Log in / Log out | Account / Login (GET, POST), Logout (POST) | returnUrl | anyone | Sadien · S2 |
| My profile | Account / Index | - | any signed-in | Sadien · S3 |
| Edit my profile | Account / EditProfile (GET, POST) | - | any signed-in | Sadien · S3 |
| Change my password | Account / ChangePassword (GET, POST) | - | any signed-in | Sadien · S3 |
| Customer home (My Accounts) | BankAccounts / Index | message | Customer | Sadien · S5 |
| Apply for an account | BankAccounts / Apply (GET, POST), ConfirmIraOption (POST) | type (optional) | Customer | Sadien · S4 |
| Rename an account | BankAccounts / Rename (GET, POST) | id | Customer | Sadien · S6 |
| Activate / deactivate any account | BankAccounts / Manage, ToggleActive (POST) | id | Admin | Sadien · S7 |
| Account detail (balances + all transactions) | Transactions / AccountDetail | id (AccountID) | Customer (own), Employee, Admin | Lukas · L1 |
| Transaction search form | Transactions / DetailedSearch | accountId | Customer (own), Employee, Admin | Lukas · L1 |
| Transaction search results | Transactions / DisplaySearchResults (GET) | TransactionSearchViewModel | Customer (own), Employee, Admin | Lukas · L1 |
| Transaction detail | Transactions / Details | id (TransactionID) | Customer (own), Employee, Admin | Lukas · L2 |
| Deposit | Transactions / Deposit (GET, POST) | accountId (optional) | Customer | Lukas · L3 |
| Withdraw | Transactions / Withdraw (GET, POST) | accountId (optional) | Customer | Lukas · L4 |
| Transfer + confirm page | Transactions / Transfer (GET, POST), ConfirmTransfer (POST) | fromAccountId, toAccountId, amount (optional, for L7 prefill) | Customer | Lukas · L5 |
| Find an account by number | Transactions / Lookup (GET) | accountNumber | Employee, Admin | Lukas · L6 |
| AI transaction assistant (extra credit) | Transactions / Assistant (GET, POST) | - | Customer | Lukas · L7 |
| Investment entry point | Portfolio / Index | - | Customer | Preston · P1 |
| Portfolio detail | Portfolio / Details | id (AccountID), message | Customer (own), Employee, Admin | Preston · P1 |
| Buy stock | Portfolio / Buy (GET, POST) | id (portfolio AccountID), stockId, shares, fundingAccountId (all optional) | Customer | Preston · P2 |
| Sell stock + summary + confirm | Portfolio / Sell (GET, POST), ConfirmSale (POST) | id (portfolio AccountID) | Customer | Preston · P3 |
| Purchase lot details | Portfolio / LotDetails | id (StockHoldingID) | Customer (own), Employee, Admin | Preston · P3 |
| Pending investment applications | Portfolio / PendingApplications, Approve (POST), Reject (POST) | id | Admin | Preston · P4 |
| Process investment accounts (bonus) | Portfolio / ProcessInvestmentAccounts (POST) | - | Admin | Preston · P5 |
| Securities list | Stocks / Index | - | any signed-in | Preston · P6 |
| Add a security | Stocks / Create (GET, POST) | - | Admin | Preston · P6 |
| Stock types | StockTypes / Index, Create (GET, POST) | - | Admin | Preston · P6 |
| Securities chatbot (extra credit) | Stocks / Chat (GET, POST) | - | Customer | Preston · P7 |
| Create a dispute (+ AI draft) | Disputes / Create (GET, POST), GenerateDraft (POST) | transactionId | Customer | Heidi · H3, H4 |
| Dispute list | Disputes / Index | showAll (bool) | Admin | Heidi · H5 |
| Resolve a dispute | Disputes / Resolve (GET, POST) | id (DisputeID) | Admin | Heidi · H5 |
| Admin home (tasks awaiting attention) | Admin / Index | - | Admin | Heidi · H1 |
| Pending large deposits | Admin / PendingDeposits, ApproveDeposit (POST), RejectDeposit (POST) | id (TransactionID) | Admin | Heidi · H2 |
| Employee home | Employees / Home | - | Employee, Admin | Heidi · H6 |
| Manage customers | Customers / Index, Details, Edit (GET, POST), ResetPassword (GET, POST), ToggleActive (POST) | id (user Id), search | Employee, Admin | Heidi · H6 |
| Manage employees | Employees / Index, Create (GET, POST), Edit (GET, POST), ResetPassword (GET, POST), ToggleActive (POST) | id (user Id) | Admin | Heidi · H7 |

Role homes after login: Customer → `BankAccounts/Index`, Employee → `Employees/Home`, Admin → `Admin/Index`.

### 5.2 Shared model rules, controller methods, and services (signatures are the contract)

The owner writes these first (§7.0). Everyone else calls them and never re-implements the rule. Rules live on models or in private controller methods; there are no helper classes (§4.2).
Property names (`IsActive`, `ApprovalStatus`, `Birthday`, `TransactionType`, ...) must be adjusted to
match the real models.

**Rules on models (calculated, get-only; no migration)**

```csharp
//Account (Sadien S0 / Lukas L0 markers)
public const Decimal LARGE_DEPOSIT_LIMIT = 5000m;      //D1: >= this needs admin approval
public const Int64 FIRST_ACCOUNT_NUMBER = 2290000001;
public const Decimal IRA_CONTRIBUTION_LIMIT = 5000m;
public const Decimal IRA_UNQUALIFIED_MAX = 3000m;
public const Decimal IRA_UNQUALIFIED_FEE = 30m;
public const String IRA_FEE_DESCRIPTION = "Fee: Unqualified IRA distribution";

public String MaskedNumber { get; }                    //"XXXXXX0003" (D17)
public String DropdownText { get; }                    //AccountName | XXXXXX0003 | $1,234.56
public String StatusText { get; }                      //"Active" / "Inactive"
public Boolean CanUse { get; }                         //active AND (not investment OR Approved)
public String DefaultName { get; }                     //"Longhorn Checking" ... (D25)
public Boolean WouldOverdraw(Decimal decTotalOut)      //Balance - decTotalOut < 0 (D2)
public Decimal IraContributions { get; }               //D5: deposits + transfers INTO it, Approved/Pending, active; Include(Transactions) first
public Decimal RemainingIraContribution { get; }       //limit minus contributions, never below 0

//Transaction (Lukas)
public Boolean IsMoneyOut { get; }    //Withdraw/Fee always; Transfer when Amount < 0; Deposit/Bonus never
public Decimal SignedAmount { get; }  //negative = out, positive = in (works with the seed's mixed signs)
```

**Rules on `AppUser` (Sadien; calculated, get-only)**

```csharp
public const Int32 IRA_MAX_CONTRIBUTION_AGE = 70;      //D4: 70 can still contribute
public const Int32 IRA_QUALIFIED_AGE = 65;             //D4: 65 is qualified
public Int32 Age { get; }                              //whole years as of today; 0 if no birthday
public Boolean CanContributeToIra { get; }             //age <= 70 (no birthday = false)
public Boolean IsQualifiedForIraDistribution { get; }  //age >= 65 (no birthday = false)
//a disabled profile (D12, view-only) is simply IsActive == false
```

**Private controller methods (write them in the controller that needs them)**

```csharp
//BankAccountsController (Sadien): highest existing AccountNumber + 1, or Account.FIRST_ACCOUNT_NUMBER if none
private async Task<Int64> GetNextAccountNumberAsync()

//BankAccountsController / AccountController (Sadien): true if the customer has an account in any status
private async Task<Boolean> HasAnyAccountAsync(String strUserName)

//PortfolioController (Preston): loads one investment account with StockHoldings -> Stock -> StockType,
//StockHoldings -> StockSales, StockHoldings -> FeeTransaction/PurchaseTransaction, Transactions, and User,
//ordered by PurchaseDate then StockHoldingID (FIFO), so the Account properties below see the data
private async Task<Account?> LoadPortfolioAsync(Int32 intAccountID)

//TransactionsController (Lukas): D2/D15 emails the customer that a transaction was rejected for insufficient funds
private async Task SendInsufficientFundsEmailAsync(AppUser user, Account account, Decimal decAttempted, String strWhatHappened)
```

If two controllers need the same multi-line database rule, put the logic on a model property instead (as with the IRA contribution rule) rather than copying the method. A one-line query may be repeated.

**Portfolio rules on `Account` / `StockHolding` (Preston; calculated, get-only)**

```csharp
//Account
public const Decimal PURCHASE_FEE = 10m;
public const Decimal SALE_FEE = 15m;
public const Decimal BONUS_RATE = 0.10m;
public Boolean IsBalanced { get; }      //D9: >= 2 Ordinary stocks, >= 1 Index Fund, >= 1 Mutual Fund (lots with shares left)
public Decimal TotalFees { get; }       //active Fee transactions on the account + fees on the investment account (OD1), each once; also counts linked FeeTransactions
public Decimal? GetStockValue(Dictionary<String, StockQuote> quotes)   //null if ANY needed price is missing (D8)

//StockHolding (already exists)
public int SharesRemaining { get; }     //SharesPurchased minus sum of StockSale.SharesSold
```

Include the related data (see `LoadPortfolioAsync` above) before reading these properties.

**Services (registered in `Program.cs`, injected into controllers)**

```csharp
//Heidi, H0 - copied from HW6 (keep whatever method name the HW6 file uses)
public interface IGeminiService
{
    Task<String> GetResponseAsync(String prompt);
}

//Heidi, H0 - adds "Team 7: " to every subject; never throws (a failed email must not break a banking action)
public interface IEmailService
{
    Task SendEmailAsync(String strToEmail, String strSubject, String strBody);
}

//Preston, P0 - returns null if the price can't be retrieved for any reason (D8)
public interface IStockPriceService
{
    Task<StockQuote> GetQuoteAsync(String strTicker);
}

//Preston, P0 - in Services/StockQuote.cs
public class StockQuote
{
    public String Ticker { get; set; } = "";
    public Decimal Price { get; set; }
    public DateTime RetrievedAt { get; set; }
    public String Source { get; set; } = "";   //shown to users, e.g. "Finnhub"
}
```

### 5.3 Navbar links per role (Sadien builds all of them in S0, even before the pages exist)

| Role | Links (Controller/Action) |
|---|---|
| Anonymous | Home (Home/Index) · Open an Account (Account/Register) · Log In (Account/Login) |
| Customer | My Accounts (BankAccounts/Index) · Deposit (Transactions/Deposit) · Withdraw (Transactions/Withdraw) · Transfer (Transactions/Transfer) · Invest (Portfolio/Index) · Securities (Stocks/Index) · Profile (Account/Index) · Log Out |
| Employee | Employee Home (Employees/Home) · Customers (Customers/Index) · Find Account (Transactions/Lookup) · Profile (Account/Index) · Log Out |
| Admin | Admin Home (Admin/Index) · Customers (Customers/Index) · Employees (Employees/Index) · Accounts (BankAccounts/Manage) · Disputes (Disputes/Index) · Deposits (Admin/PendingDeposits) · Investment Apps (Portfolio/PendingApplications) · Securities (Stocks/Index) · Stock Types (StockTypes/Index) · Find Account (Transactions/Lookup) · Profile (Account/Index) · Log Out |

Extra-credit AI pages get a link only once they work (owner tells Sadien).

### 5.4 Program.cs additions and secrets (ask before editing; add only these lines)

```csharp
//before builder.Build()
builder.Services.AddHttpClient();                                       //Heidi, H0 (only once)
builder.Services.AddScoped<IGeminiService, GeminiService>();            //Heidi, H0
builder.Services.AddScoped<IEmailService, EmailService>();              //Heidi, H0
builder.Services.AddScoped<IStockPriceService, StockPriceService>();    //Preston, P0
```

Secrets (run in the folder with the .csproj; never commit the values):

```
dotnet user-secrets init
dotnet user-secrets set "Gemini:ApiKey" "YOUR_KEY"
dotnet user-secrets set "Email:Address" "team-dummy-address@gmail.com"
dotnet user-secrets set "Email:Password" "YOUR_GMAIL_APP_PASSWORD"
dotnet user-secrets set "StockApi:ApiKey" "YOUR_KEY"
```

Azure App Service → Configuration (two underscores replace the colon): `Gemini__ApiKey`,
`Email__Address`, `Email__Password`, `StockApi__ApiKey`. Each team member sets their own user-secrets.

---

## 6. File ownership map (no one edits another member's files)

If you need a change in someone else's file, write down exactly what you need and the user passes it on.

| Owner | Owns (create and edit) |
|---|---|
| **Sadien** | `Controllers/HomeController.cs`, `Controllers/AccountController.cs`, `Controllers/BankAccountsController.cs` · `Views/Home/*`, `Views/Account/*`, `Views/BankAccounts/*` · `Views/Shared/_Layout.cshtml`, `Views/Shared/Error.cshtml`, `Views/Shared/Success.cshtml`, `Views/_ViewImports.cshtml`, `wwwroot/css/site.css` · `Models/AppUser.cs`, `Models/Account.cs` (+ its enums) · view models: `RegisterViewModel`, `LoginViewModel`, `EditProfileViewModel`, `ChangePasswordViewModel`, `ApplyViewModel`, `RenameAccountViewModel` · `DAL/AppDbContext.cs` (only if the team agrees a DbSet is needed) |
| **Lukas** | `Controllers/TransactionsController.cs` · `Views/Transactions/*` · `Models/Transaction.cs` (+ TransactionType, ApprovalStatus enums) · view models: `AccountDetailViewModel`, `TransactionSearchViewModel`, `DepositViewModel`, `WithdrawViewModel`, `TransferViewModel`, `AssistantViewModel` |
| **Preston** | `Controllers/PortfolioController.cs`, `Controllers/StocksController.cs`, `Controllers/StockTypesController.cs` · `Views/Portfolio/*`, `Views/Stocks/*`, `Views/StockTypes/*` · `Services/IStockPriceService.cs`, `Services/StockPriceService.cs`, `Services/StockQuote.cs` · `Models/Stock.cs`, `Models/StockType.cs`, `Models/StockHolding.cs`, `Models/StockSale.cs` · view models: `PortfolioDetailViewModel`, `BuyStockViewModel`, `SellStockViewModel`, `ChatViewModel` |
| **Heidi** | `Controllers/DisputesController.cs`, `Controllers/AdminController.cs`, `Controllers/EmployeesController.cs`, `Controllers/CustomersController.cs` · `Views/Disputes/*`, `Views/Admin/*`, `Views/Employees/*`, `Views/Customers/*` · `Services/IGeminiService.cs`, `Services/GeminiService.cs`, `Services/IEmailService.cs`, `Services/EmailService.cs` · `Models/Dispute.cs` (+ DisputeStatus enum) · view models: `DisputeCreateViewModel`, `DisputeResolveViewModel`, `CustomerEditViewModel`, `EmployeeCreateViewModel`, `EmployeeEditViewModel`, `ResetPasswordViewModel` |
| **Frozen (nobody)** | `Seeding/*`, `Controllers/SeedController.cs`, `Views/Seed/*`, existing `Migrations/*`, `RoleAdminController` |
| **Shared, ask first** | `Program.cs` (only §5.4 lines, by the person listed) · new migrations (one person at a time, after pulling `main`, announced in the team chat, named `P2_<Name>_<Change>`) · this `CLAUDE.md` |

**Phase 1 leftovers (already in the project, verified):** read-only seed list controllers and views exist
for `BankAccounts`, `Customers`, `Disputes`, `Employees`, `Stocks`, `StockTypes`, `StockHoldings`,
`StockSales`, and `Transactions`, each with only an `Index` and no `[Authorize]`. The navbar has a
"Seed Data" dropdown. Rules:
- The owner of each controller (§6) **replaces or extends** its `Index` to match §5.1 and adds the right
  `[Authorize]`. Example: `Disputes/Index` becomes Heidi's admin dispute list, not the all-rows seed list.
- `StockHoldingsController`, `StockSalesController`, and their views belong to **Preston**. Leave them as
  read-only admin pages (`[Authorize(Roles = "Admin")]`) or ask the team before removing anything.
- `SeedController` stays frozen and must remain reachable by URL (`/Seed/Index`) because §7.5 re-seeds
  through it. Sadien decides with the team whether the "Seed Data" dropdown stays for admins only or is
  removed from the navbar before submission. Customers must never see it.

Git habits (Q112, Q117): pull `main` before starting a task, work on a branch named
`<name>/<task-id>` (for example `lukas/L3`), merge to `main` often in small pieces. Commit history is part
of how individual contribution is judged, so each member commits their own tasks.

---

## 7. Task list by team member

Each task is written so the user can say **"I am <Name>. Do <ID>."** Every task block lists the files
it owns, what it depends on, what to build, and a "Done when" test list. A task is finished only when
every "Done when" box passes in the browser.

Workload is split evenly by theme (each member has roughly 16 points of work, where a small page ≈ 1,
a normal page ≈ 2, a page with heavy rules ≈ 3):

| Member | Theme | Core tasks | Extra credit |
|---|---|---|---|
| Sadien | Foundation, customer accounts & profiles | S0-S8 | - |
| Lukas | Money movement & transaction history | L0-L6 | L7 (AI natural-language transactions) |
| Preston | Investments & securities | P0-P6 | P7 (AI securities chatbot) |
| Heidi | Admin, employees, disputes + the **required** AI feature | H0-H7 | - |

### 7.0 Build order and dependencies (Tue Dec 1 is day one; due Mon Dec 7 at noon, so about six days)

| When | Sadien | Lukas | Preston | Heidi |
|---|---|---|---|---|
| **Tue Dec 1 (foundation first)** | **S0** quick check → S0 helpers + navbar (merge tonight) | **L0** IRA rules on models (merge tonight), then L1 | **P0** price service + portfolio rules (merge tonight), then P6 | **H0** Gemini + Email services (merge tonight), then H1 |
| Wed-Thu | S1, S2, S3 | L1, L2, L3 | P1, P2 | H2, H3, H4 |
| Thu-Fri | S4, S5, S6, S7 | L4, L5, L6 | P3, P4, P5 | H5, H6, H7 |
| Fri | Core feature freeze. Everyone tests other members' pages using §8 | | | |
| Sat | Fix bugs. Extra credit only if all core tasks pass | L7 (optional) | P7 (optional) | help test |
| Sun-Mon | **S8 + §7.5** with the whole team: deploy, re-seed, final run-through, submit before noon | | | |

Cross-member dependencies (the caller codes against §5 names and waits for the owner's merge):
S4 needs L0 (Account IRA properties, AppUser IRA properties) and H0 (email). L1-L5 need S0 (Account and Transaction properties). L3-L5 need H0.
P2-P5 need S0 and P0. H2, H5 need S0. H1 links to P4/P5. L2 links to H3. L7 links to P2. H6 links to L1 and P1.

---

### Sadien: Foundation, Customer Accounts & Profiles

#### S0 - Model audit + shared foundation (do this first; everyone depends on it)
- **Prompt:** "I am Sadien. Do S0."
- **Files:** `Models/AppUser.cs`, `Models/Account.cs` and `Models/Transaction.cs` (get-only properties and constants only) ·
  `Views/Shared/_Layout.cshtml` · `Views/Shared/Success.cshtml` (new) · `Views/_ViewImports.cshtml` ·
  `Controllers/HomeController.cs` (redirect logic)
- **Build:**
  1. **Audit first, no edits.** Read every model, `AppDbContext`, and the seeding classes. Report a table
     with one row per item in §3.1 and OD3: matches / differs / missing, and the real name in the code.
     Check especially: stored `Balance` on Account; `ApprovalStatus` (or similar) on Account and
     Transaction; `IsActive` on Account, Transaction, AppUser; `LinkedTransactionID`; Birthday on AppUser;
     TransactionType has `Bonus`; DisputeStatus has `Accepted`; StockHolding has PurchaseTransaction and
     FeeTransaction; StockSale exists; the seeded transfer pairs (tx 4/5, 8/9, 11/12) are linked through
     `LinkedTransactionID`; the seeded StockHoldings point at their seeded purchase and fee transactions.
     OD2 and OD3 are already decided (§3.3). OD1 follows the seed (decided), so **do not stop here**;
     report the table and continue with steps 2-7.
  2. Write the model properties exactly as in §5.2 (rules live on models, not in helper classes).
  3. Add the Account and Transaction get-only properties and constants (§5.2).
  4. Create `Success.cshtml` (`@model String[]`, green `alert alert-success`, loop over the messages,
     a "Home" button to `Home/Index`). Copy the structure of the template's `Error.cshtml`.
  5. `_Layout.cshtml`: collapsing Bootstrap navbar (`navbar-expand-lg` + toggler), the viewport meta tag,
     `container` body, every link in §5.3 shown with `User.IsInRole(...)` / signed-in checks, Log In /
     Log Out from the template. Links to pages that don't exist yet are expected.
  6. Views already import the Models namespace, so no extra `using` is needed for model properties.
  7. `Home/Index`: anonymous users see the welcome view (content in S1). Signed-in users are redirected
     to their role home (§5.1).
- **Done when:**
  - [ ] Audit table delivered (OD1-OD3 answers are already recorded in §3.3).
  - [ ] `dotnet build` passes; the model properties behave as described (spot-check `MaskedNumber`, `AppUser.Age`, `IsMoneyOut` on a seeded Withdraw and a seeded transfer).
  - [ ] Navbar shows the right links for anonymous, `cbaker@freezing.co.uk`, `t.jacobs@longhornbank.neet`, `a.taylor@longhornbank.neet`.
  - [ ] Narrow browser window (F12 device mode) → navbar collapses into a hamburger; nothing overflows sideways.

#### S1 - Welcome page (anonymous)
- **Prompt:** "I am Sadien. Do S1."
- **Files:** `Views/Home/Index.cshtml`, `HomeController.Index`
- **Build:** a welcome page for visitors who aren't logged in that advertises Longhorn Bank's products:
  checking, savings, IRA, and investment accounts (one or two sentences each, Bootstrap cards in a
  responsive grid `col-12 col-md-6 col-lg-3`), and at least one clear link for new customers to apply
  (→ `Account/Register`) plus a Log In button.
- **Done when:**
  - [ ] Logged out → welcome page with all four products and an "Open an Account" link that goes to Register.
  - [ ] Logged in as a customer, employee, or admin → visiting `/` redirects to that role's home.
  - [ ] Looks right at phone, tablet, and desktop widths.

#### S2 - Register (create customer profile), login redirect, terminated-employee block
- **Prompt:** "I am Sadien. Do S2."
- **Files:** `AccountController` (Register, Login), `Views/Account/Register.cshtml`, `Views/Account/Login.cshtml`,
  `RegisterViewModel` (extend the template's; don't rewrite it)
- **Depends on:** S0
- **Build:**
  - Register fields, all required except middle initial: first name, middle initial (optional, 1 letter),
    last name, street, city, state, ZIP, email, password, confirm password, phone, birthday (D19 validation;
    birthday must be in the past). Email is the username.
  - New users: role `Customer`, `IsActive = true`, then sign in and redirect to `BankAccounts/Apply`
    (they must apply for a product before doing anything else).
  - Login: email + password. If there's a `returnUrl`, go there; otherwise redirect by role (§5.1).
  - Terminated employees/admins (`IsActive == false` and not a Customer) can't log in: show
    "Your employee account is no longer active. Please contact an administrator." (D13).
    Disabled **customers can** still log in (D12).
  - Don't touch the password options in `Program.cs` (D18).
- **Done when:**
  - [ ] Registering with a missing field, letters in ZIP/phone, or a 3-letter state shows validation messages.
  - [ ] A new customer lands on the Apply page after registering and appears in AspNetUsers with the Customer role.
  - [ ] `t.jacobs@...` → Employee home; `a.taylor@...` → Admin home; `cbaker@...` → My Accounts.
  - [ ] After H7 terminates an employee, that employee sees the blocked message at login. (Re-seed after testing.)

#### S3 - My profile (customers and employees) + change password
- **Prompt:** "I am Sadien. Do S3."
- **Files:** `AccountController` (Index, EditProfile, ChangePassword), `Views/Account/Index.cshtml`,
  `EditProfile.cshtml`, `ChangePassword.cshtml`, `EditProfileViewModel`, `ChangePasswordViewModel`
  (read the template first; it may already have ChangePassword)
- **Build:**
  - Profile page shows first name, last name, middle initial, street, city, state, ZIP, phone, email
    (and birthday for customers). Never the password.
  - Customers may edit first name, last name, middle initial, street, city, state, ZIP, phone.
    Email and birthday are shown read-only and can't change (bind only the editable fields in the view model).
  - Employees/admins editing their own profile may change only street, city, state, ZIP, phone (spec:
    Modify Employee Profile). Name shown read-only.
  - Change password: old password, new password, confirm new password (`[Compare]`), using
    `ChangePasswordAsync`. Show Identity's error messages; show a success message on success.
- **Done when:**
  - [ ] cbaker edits his phone and city → saved, shown on the profile page; email/birthday can't be changed.
  - [ ] t.jacobs can edit address/phone but not name.
  - [ ] Wrong old password → error; mismatched new passwords → validation error; correct → can log in with the new password. (Re-seed afterward.)

#### S4 - Apply for an account (checking, savings, IRA, investment)
- **Prompt:** "I am Sadien. Do S4."
- **Files:** `BankAccountsController` (Apply GET/POST, ConfirmIraOption POST), `Views/BankAccounts/Apply.cshtml`,
  `Views/BankAccounts/IraOverLimit.cshtml`, `ApplyViewModel`
- **Depends on:** S0, L0 (`CanContributeToIra`), H0 (`IEmailService`), OD3 (Account approval status)
- **Build:**
  - Form: account type dropdown (Checking, Savings, IRA, Investment) and initial deposit. Only these two
    are required (spec). Optional `type` route value preselects the type (used by "Open an investment
    account" on the home page).
  - Block with a clear message: disabled profile (D12); a second IRA; a second investment account (D10).
  - Initial deposit: required and > $0 for checking, savings, IRA; optional (≥ $0) for investment (D26).
  - IRA: customer must be ≤ 70 to contribute (D4). The initial deposit counts toward the $5,000 limit (D5),
    so over $5,000 → `IraOverLimit` page with the three D5 choices (set it to $5,000 / edit / cancel).
  - Create the Account: `AccountNumber = await GetNextAccountNumberAsync()` (private method in this controller, §5.2), default name
    (D25), `Balance = 0`, `IsActive = true`, `ApprovalStatus = null` for checking/savings/IRA (matches the seed) and
  **Pending** for investment (D10), User = current user.
  - If the initial deposit > 0, create a Deposit transaction (description `Initial deposit`, date today,
    amount signed +). If ≥ $5,000 → Pending, balance stays 0 (D1). Otherwise Approved and
    `account.Balance += amount`. One `SaveChangesAsync()` for account + transaction (§4.13).
  - Confirmation (Success view): account type, name, masked number, and either "deposit added" or
    "deposit pending admin approval". Investment accounts: "awaiting admin approval before you can buy stock."
  - Email `Team 7: Your new Longhorn account` for every successful application (D15).
- **Done when:**
  - [ ] `fd@aool.com` (no accounts) applies for checking with $100 → new number 2290000029 (next after the seed), balance $100, confirmation shown, email sent.
  - [ ] A $5,000 initial deposit → account created, balance $0, pending deposit visible on the account detail page (L1) and on the admin's pending list (H2).
  - [ ] cbaker can't open a second IRA; mb can't open a second investment account.
  - [ ] Dixon (96) can't put an initial deposit into an IRA. Kelly Nelson (70) can.
  - [ ] IRA with $6,000 → over-limit page; "set to $5,000" works; "cancel" saves nothing.
  - [ ] A new investment application shows as Pending and appears on P4's list.

#### S5 - Customer home (My Accounts) + "must apply first" gate
- **Prompt:** "I am Sadien. Do S5."
- **Files:** `BankAccountsController.Index`, `Views/BankAccounts/Index.cshtml`
- **Depends on:** S0, S4
- **Build:**
  - `[Authorize(Roles = "Customer")]`. If `HasAnyAccountAsync` is false → redirect to Apply (spec: must
    apply first). Lukas and Preston do the same check at the top of their customer GET actions with a private `HasAnyAccountAsync` in their own controller (one line: `_context.Accounts.AnyAsync(a => a.User.UserName == User.Identity.Name)`; a private method can't be shared across controllers, and a one-line query is fine to repeat).
  - Table of the customer's accounts: account name, type, masked number (last 4 only), balance, status
    (`Active` / `Inactive` / `Pending approval` for investment). Inactive accounts stay visible (D11).
  - Links per row: Details (checking/savings/IRA → `Transactions/AccountDetail/{id}`; investment →
    `Portfolio/Details/{id}`), Deposit and Withdraw (`asp-route-accountId`), Rename. Hide the action
    links for inactive accounts, and hide all change links when the profile is disabled (show a notice:
    "Your profile is disabled. You can view your accounts but can't make changes.").
  - Buttons: "Apply for Another Account" (→ Apply) and "Open an Investment Account" (→ Apply with
    `type` = investment, hidden if they already have one). Show `ViewBag.Message` from the route value.
- **Done when:**
  - [ ] cbaker sees 4 accounts with only the last 4 digits and seeded balances ($4,523.00, $1,000.00, $1,000.00, $1.00).
  - [ ] `fd@aool.com` is sent to Apply until they open an account.
  - [ ] An account deactivated by an admin (S7) shows "Inactive" and has no deposit/withdraw/rename links.
  - [ ] A customer disabled by an employee (H6) sees the notice and no change links.

#### S6 - Rename an account
- **Prompt:** "I am Sadien. Do S6."
- **Files:** `BankAccountsController.Rename` (GET/POST), `Views/BankAccounts/Rename.cshtml`, `RenameAccountViewModel`
- **Build:** customer can rename their own **active** account (not when the profile is disabled). Name
  required. Account number never changes (shown read-only, masked). Ownership check. Success → redirect
  to Index with a message.
- **Done when:**
  - [ ] cbaker renames 2290000021 → new name on the home page; number unchanged.
  - [ ] Typing the URL for another customer's account → Error view. Inactive account → error message.

#### S7 - Admin: activate / deactivate any account
- **Prompt:** "I am Sadien. Do S7."
- **Files:** `BankAccountsController.Manage`, `ToggleActive` (POST), `Views/BankAccounts/Manage.cshtml`
- **Build:** `[Authorize(Roles = "Admin")]` separate page listing every account: customer name, full
  account number, account name, type, balance, status. Optional search box by account number or customer
  last name. A button per row to Deactivate/Activate (POST + `[ValidateAntiForgeryToken]`). Balance and
  history stay intact (D11). Confirmation message after each change.
- **Done when:**
  - [ ] a.taylor deactivates 2290000022 → cbaker sees it as Inactive and can't deposit into it; reactivating restores everything.
  - [ ] Customers and employees get Access Denied at `/BankAccounts/Manage`.

#### S8 - Deployment and data-reset lead (with the whole team; see §7.5)
- **Prompt:** "I am Sadien. Do S8."
- **Build:** walk the team through §7.5 step by step. Ask before every database command.

---

### Lukas: Money Movement & Transaction History

#### L0 - IRA and overdraft rules (do this first; Sadien's S4 needs it)
- **Prompt:** "I am Lukas. Do L0."
- **STATUS: done.** The IRA and overdraft rules now live on the models (`Account.IraContributions`,
  `Account.RemainingIraContribution`, `Account.WouldOverdraw`, IRA constants) and in
  `AppUser` (`CanContributeToIra`, `IsQualifiedForIraDistribution`), per the §4.2 convention.
  The email method and the `Bonus` enum member are in **L1** ("Carried over from L0"). Do not redo the finished work.
- **Files:** `Models/Account.cs`, `Models/Transaction.cs`, `Models/AppUser.cs` (all done)
- **Done when:**
  - [x] Build passes; the members above exist.
  - [ ] cbaker's IRA (2290000023) shows $1,500 contributed and $3,500 remaining (checked in L1 or L3 with a temporary test; remove it after).

#### L1 - Account detail page + transaction search and sort
- **Prompt:** "I am Lukas. Do L1."
- **Files:** `TransactionsController` (AccountDetail, DetailedSearch, DisplaySearchResults),
  `Views/Transactions/AccountDetail.cshtml`, `Views/Transactions/DetailedSearch.cshtml`,
  `AccountDetailViewModel` (Account + List<Transaction>), `TransactionSearchViewModel` (§4.6)
- **Depends on:** S0; H0 (`IEmailService`, merged)
- **Carried over from L0 (do these first, before the L1 pages):**
  1. Add a **private** `SendInsufficientFundsEmailAsync(AppUser user, Account account, Decimal decAttempted, String strWhatHappened)`
     to `TransactionsController`, using the injected `IEmailService` (H0 is merged) (D2/D15). It writes a plain
     message: what was attempted, the account (`account.MaskedNumber`), the amount, and that nothing was charged.
  2. Add `Bonus` to `Models/TransactionType.cs` after `Fee` (OD3; ask first; no migration). P5 needs it.
  3. Verify cbaker's IRA 2290000023: $1,500 contributed, $3,500 remaining, with a temporary test; remove it.
- **Build:**
  - Customers: own accounts only, and redirect to Apply if `HasAnyAccountAsync` is false. Employees and
    admins: any account (this is the spec's "employee transaction search").
  - Header: account name, number (masked for customers, full for employees/admins), type, status,
    **available balance** (= Balance; excludes pending), **pending deposits** total plus a small list of the
    pending ones ("awaiting admin approval"). Investment accounts get a "Portfolio Details" button
    (→ `Portfolio/Details/{id}`).
  - Customer action buttons: Deposit, Withdraw, Transfer (hidden if the account is inactive or the
    profile is disabled).
  - Table of every active transaction for the account (D23), columns **in this order**: Transaction number
    (link `### - View` → Details), type, description, amount (signed, D24), then date and approval status.
    Default sort: date, newest first.
  - "Displaying X of Y Transactions" on every listing and search (Y = all active transactions on this account).
  - "Search Transactions" button → DetailedSearch (scaffolded Create view of the search view model with
    the account ID in a hidden field). Criteria, any combination (AND): description (textbox, Contains),
    type (enum dropdown + "All Types"), amount from/to (inclusive, absolute amount), transaction number
    (textbox, exact), date from/to (date pickers, inclusive). Sort field (number, type, description,
    amount, date) + direction (ascending/descending) chosen **on the same search page**. Blank = skip.
  - DisplaySearchResults filters with LINQ (§4.8) and returns the AccountDetail view with the results.
    Zero results → "Displaying 0 of Y Transactions" and the table headers stay.
- **Done when:**
  - [ ] cbaker → 2290000021 shows its seeded transactions, $4,523.00 available, "Displaying N of N Transactions".
  - [ ] On 2290000021, type = Transfer + amount $1,000-$5,000 + sort by amount descending returns tx 9 ($3,000) then tx 5 ($1,200), "Displaying 2 of 5 Transactions".
  - [ ] Description search "Stock Purchase" finds transaction 13. Date range Apr 1-Apr 14, 2026 returns tx 13 (Apr 1) and tx 5 (Apr 14) but not tx 10 (Apr 19), proving both end days are included.
  - [ ] cbaker typing another customer's account ID → Error view. t.jacobs can open any account.

#### L2 - Transaction detail page
- **Prompt:** "I am Lukas. Do L2."
- **Files:** `TransactionsController.Details`, `Views/Transactions/Details.cshtml`
- **Depends on:** L1; reads `Dispute` data (Heidi's model, read-only queries are fine)
- **Build:**
  - Shows transaction number, amount (signed), date, type, description, comments, approval status, and
    the account(s): name + number (masked for customers). For a transfer, also show the linked account
    (through `LinkedTransactionID`).
  - Dispute section only if the transaction has disputes, newest first: status, customer comment, correct
    amount, delete requested (Yes/No), **admin comment directly below the customer comment** (any status),
    and the resolving admin's email when resolved (D14).
  - "Dispute This Transaction" button → `Disputes/Create?transactionId=` shown only when: the user is the
    owning customer, profile active, transaction active and Approved, no dispute currently Submitted, and
    none ever Accepted. Employees/admins never see it (spec).
  - An inactive transaction shows "This transaction was removed after an accepted dispute."
  - Back link to the account detail page.
- **Done when:**
  - [ ] cbaker → tx 10 shows the Submitted dispute and no Dispute button; tx 7 shows Adjusted; tx 14 shows Rejected and does show the button.
  - [ ] Tx 4 (transfer) shows both 2290000022 and 2290000021 (masked for cbaker, full for t.jacobs). If S0's audit found the seeded pairs aren't linked, show only this account for seeded transfers and tell the user.
  - [ ] t.jacobs sees the page with no Dispute button; another customer gets the Error view.

#### L3 - Deposit page
- **Prompt:** "I am Lukas. Do L3."
- **Files:** `TransactionsController.Deposit` (GET/POST), `Views/Transactions/Deposit.cshtml`,
  `Views/Transactions/IraOverLimit.cshtml`, `DepositViewModel`
- **Depends on:** S0, L0, H0, OD2
- **Build:**
  - Account dropdown (customer's usable accounts, `DropdownText`), amount, date (default today, D3/OD2),
    optional description and comments. `accountId` route value preselects the account.
  - Rules in order: profile active (D12); account owned, active, usable (`CanUseAccount`, D11);
    amount > 0 (spec); if IRA: age ≤ 70 (D4), today-or-later date (OD2), and the D5 limit using
    `GetRemainingIraContributionAsync`. Over the limit → IraOverLimit page with set-to-remaining / edit / cancel.
  - Amount ≥ $5,000 → Deposit saved as Pending, balance unchanged, message "Your deposit is pending admin
    approval and is not yet included in your available balance." (D1). Otherwise Approved and
    `account.Balance += amount`. One save.
  - Success view with amount, account (masked), and the new available balance.
- **Done when:**
  - [ ] cbaker deposits $50 into 2290000021 → balance $4,573.00 and the deposit appears in the list.
  - [ ] $0 or a negative amount → error. $5,000 → pending, balance unchanged, shows in H2's list.
  - [ ] cbaker deposits $4,000 into his IRA → over-limit page offering $3,500; choosing it saves $3,500; cancel saves nothing.
  - [ ] Deposits into inactive accounts or by disabled customers are refused.

#### L4 - Withdraw page (including IRA distributions)
- **Prompt:** "I am Lukas. Do L4."
- **Files:** `TransactionsController.Withdraw` (GET/POST), `Views/Transactions/Withdraw.cshtml`, `WithdrawViewModel`
- **Depends on:** S0, L0, H0
- **Build:**
  - Same form shape as Deposit. Rules: profile active; account owned, active, usable; amount > 0.
  - Non-IRA: amount ≤ balance, otherwise D2 (error + `SendInsufficientFundsEmailAsync` + save nothing).
  - IRA (D6): if `IsQualifiedDistribution` → like a normal withdrawal, no fee. If unqualified → amount
    ≤ $3,000 and the customer must pick a `FeeOption` radio button (required, no default):
    AddFeeOnTop (withdraw = amount, fee = $30, total out = amount + 30) or IncludeFeeInAmount
    (withdraw = amount − 30, fee = $30, total out = amount; amount must be > $30). Total out must be
    ≤ balance (D2). Save a Withdraw transaction and a separate Fee transaction (`IRA_FEE_DESCRIPTION`),
    `Balance -= total out`, one save.
  - Success view shows the breakdown (amount received, fee, total charged, new balance).
- **Done when:**
  - [ ] chaley withdraws $10 from 2290000025 ($4.04) → insufficient-funds message, email sent, nothing saved.
  - [ ] mackcloud withdraws $3,000 from IRA 2290000013 with "add on top" → Withdraw −$3,000 + Fee −$30, balance down $3,030. "Include" → Withdraw −$2,970 + Fee −$30.
  - [ ] Unqualified $3,500 → error (over $3,000). No fee option picked → validation error.
  - [ ] (Test IRA for victoria, 65) → no fee and no $3,000 cap. Re-seed afterward.

#### L5 - Transfer page + confirmation page
- **Prompt:** "I am Lukas. Do L5."
- **Files:** `TransactionsController.Transfer` (GET/POST), `ConfirmTransfer` (POST), `Views/Transactions/Transfer.cshtml`,
  `Views/Transactions/ConfirmTransfer.cshtml`, `TransferViewModel`
- **Depends on:** S0, L0, H0, OD2
- **Build:**
  - Two dropdowns, From and To, each showing account name, masked number, and current balance
    (`DropdownText`) for the customer's active, usable accounts (checking, savings, IRA, approved
    investment cash; D22). Amount, date (default today), optional comments. Optional route values
    `fromAccountId`, `toAccountId`, `amount` prefill the form (for L7).
  - Rules: profile active; both accounts owned and usable; From ≠ To; amount > 0.
    From an IRA → D6 distribution rules (fee option, $3,000 cap if unqualified).
    Into an IRA → D4 age, OD2 date, D5 limit (over-limit page with the three choices).
    Total out of From (amount + any fee) ≤ its balance, otherwise D2 (error + email + nothing saved).
  - POST Transfer shows **ConfirmTransfer** (§4.11): from, to (masked), amount, fee, total deducted,
    date, both balances after. Confirm / Cancel. Cancel saves nothing.
  - POST ConfirmTransfer re-checks every rule, then (§4.13 database transaction):
    outgoing Transfer on From (−amount, `Transfer to [To number]`), incoming Transfer on To
    (+amount, `Transfer from [From number]`), linked to each other through `LinkedTransactionID`,
    plus the IRA Fee transaction if any. Update both balances. Disable the Confirm button on submit (§4.15).
  - Success view with both accounts and new balances.
- **Done when:**
  - [ ] cbaker transfers $100 from 2290000021 to 2290000022 → confirm page → both balances change, two linked Transfer rows with the spec descriptions; each transaction's detail page shows both accounts.
  - [ ] Cancel on the confirm page → nothing saved.
  - [ ] Transfer into cbaker's IRA over $3,500 → over-limit choices. Transfer more than the From balance → error + email, nothing saved.
  - [ ] Transfer out of mackcloud's IRA charges the $30 fee per her choice.
  - [ ] Transfer to/from mb's investment account moves cash in the portfolio's cash portion.

#### L6 - Employee "find account by number"
- **Prompt:** "I am Lukas. Do L6."
- **Files:** `TransactionsController.Lookup`, `Views/Transactions/Lookup.cshtml`
- **Build:** `[Authorize(Roles = "Employee,Admin")]` textbox for a 10-digit account number (digits only).
  Found → redirect to `AccountDetail/{id}` (works for every account type). Not found → message on the same page.
- **Done when:**
  - [ ] t.jacobs enters 2290000021 → cbaker's account detail with search. Letters or a missing number → message.

#### L7 - (Extra credit, only after L0-L6 pass) AI Option 3: transactions through natural language
- **Prompt:** "I am Lukas. Do L7."
- **Files:** `TransactionsController.Assistant` (GET/POST), `Views/Transactions/Assistant.cshtml`, `AssistantViewModel`
- **Depends on:** H0 (IGeminiService), L5, P2 (Buy accepts prefill route values)
- **Build:**
  - Customer types a request ("Transfer $10 from my savings to my checking", "Buy 10 shares of AAPL using my checking account").
  - Prompt (AI slides: instructions, user input, relevant context, constraints, output format): send only
    account **names, types, and last 4 digits** and the list of available tickers. Never send full account
    numbers, passwords, or personal information. Ask for JSON only: `action` (transfer/buy/unclear),
    `fromAccount`, `toAccount`, `amount`, `ticker`, `shares`, `question` (what's missing).
  - Parse safely (strip code fences, try/catch). Map names to the customer's own accounts in C#. If
    anything is missing, ambiguous (two checking accounts), or not the customer's → show the AI's
    clarification question or let the customer pick from dropdowns (Q97 allows either).
  - Never execute here. Redirect to the regular review page, prefilled: transfers →
    `Transactions/Transfer?fromAccountId=..&toAccountId=..&amount=..` (customer still sees the confirm page);
    purchases → `Portfolio/Buy/{id}?stockId=..&shares=..&fundingAccountId=..`. All rules run again there.
  - Label AI output "AI-generated - please review". AI failure → friendly message; regular forms stay available.
- **Done when:**
  - [ ] Both example requests reach the correct prefilled review page; nothing happens until the customer confirms.
  - [ ] "Transfer $10 to checking" for a customer with two checking accounts asks which one.
  - [ ] Bad API key → friendly message, no crash. Double-clicking Confirm on the review page creates one transfer.

---

### Preston: Investments & Securities

#### P0 - Stock price service + portfolio rules (do this first)
- **Prompt:** "I am Preston. Do P0."
- **Files:** `Services/IStockPriceService.cs`, `Services/StockPriceService.cs`, `Services/StockQuote.cs`,
  portfolio properties on `Models/Account.cs`, one line in `Program.cs` (§5.4, ask first)
- **Depends on:** S0, H0 (`AddHttpClient` line)
- **Build:**
  - Pick a quote API with the team (any provider is fine, Q31). Prefer one with a free key and good
    coverage. Key goes in user-secrets as `StockApi:ApiKey`.
  - `StockPriceService` copies the shape of `GeminiService` (HttpClient + IConfiguration, async, JSON
    deserialized into a small class as in the JSON/Web API slides). `GetQuoteAsync` returns a `StockQuote`
    with `RetrievedAt = DateTime.Now` and the source name, or **null** on any failure (bad key, timeout,
    rate limit, missing or zero price). Wrap everything in try/catch (D8).
  - To avoid rate limits on pages that list every stock, keep quotes for up to 2 minutes in a
    `private static Dictionary<String, StockQuote>` inside the service and reuse them. Always show the
    quote's `RetrievedAt` time next to the price.
  - Portfolio rules are `Account` properties as in §5.2; `LoadPortfolioAsync` is a private method in `PortfolioController` (FIFO order everywhere = `PurchaseDate`, then `StockHoldingID`).
  - Temporary test action: fetch all 21 seeded tickers and report which return null. Mutual funds
    (FXAIX, FLCEX) and some symbols (CORN, NSDQ) aren't covered by every free API. Tell the team, then
    remove the test action.
- **Done when:**
  - [ ] Most or all seeded tickers return a price; any that fail return null without crashing.
  - [ ] With a wrong key, `GetQuoteAsync` returns null (no exception reaches the page).
  - [ ] `Account.IsBalanced`: mb's portfolio is balanced, cbaker's is not (no index fund).

#### P1 - Portfolio entry point + portfolio detail page
- **Prompt:** "I am Preston. Do P1."
- **Files:** `PortfolioController` (Index, Details), `Views/Portfolio/Index.cshtml`, `Views/Portfolio/Details.cshtml`, `PortfolioDetailViewModel`
- **Depends on:** P0, S0
- **Build:**
  - `Portfolio/Index` (Customer): has an investment account → redirect to Details; Pending → "Your
    investment account is awaiting admin approval"; none → link to `BankAccounts/Apply?type=...`.
    Redirect to Apply if `HasAnyAccountAsync` is false.
  - `Portfolio/Details/{id}`: customer (own), employee, admin. Show `ViewBag.Message` from the route value.
  - **Top:** account name, number (masked for customers), Active/Inactive, approval status, and
    **BALANCED / UNBALANCED** status (spec: status at the top).
  - **Summary:** total portfolio value (cash + stock value), cash value (`Balance`), stock value, total fees
    incurred (`GetTotalFees`). If any price is unavailable → stock value and total value show
    "Unavailable" plus the D8 message (never $0).
  - **Stock portion** (listed separately from cash): one row per purchase lot with remaining shares > 0
    (fully sold lots disappear): stock name, ticker, type, purchase date, original shares, purchase price,
    remaining shares, current price (+ "as of" time), market value, links "Details" (→ LotDetails) and "Sell".
  - **Cash portion:** the portfolio's recent cash transactions (deposits from sales, fees, bonuses,
    transfers) with a link "All Cash Transactions" → `Transactions/AccountDetail/{id}`.
  - Optional (wireframe): sale history table from StockSale rows.
  - Buttons: Buy Stock (only if approved, active, profile active), Sell Stock, All Cash Transactions.
- **Done when:**
  - [ ] mb sees BALANCED, five lots (AAPL ×2, GOOG, SPY, FLCEX), live prices, correct totals, total fees $50.00.
  - [ ] cbaker sees UNBALANCED with AAPL, GME, FLCEX; cash $1.00; total fees $30.00.
  - [ ] With the price API turned off (wrong key), the page still loads, holdings are listed, prices/totals say "Unavailable".
  - [ ] Another customer's portfolio URL → Error view.

#### P2 - Buy stock
- **Prompt:** "I am Preston. Do P2."
- **Files:** `PortfolioController.Buy` (GET/POST), `Views/Portfolio/Buy.cshtml`, `BuyStockViewModel`
- **Depends on:** P0, P1, S0, H0, OD1, OD2
- **Build:**
  - Only for an **approved, active** investment account owned by a customer whose profile is active (D10, D11, D12).
  - Show every stock with name, ticker, type, current share price (+ "as of"), and the $10 purchase fee
    (spec: selecting a stock). Unavailable price → that stock can't be bought (D8).
  - Funding account dropdown with balances: the customer's active checking and savings accounts plus
    this portfolio's own cash. **Never an IRA** (spec).
  - Number of shares (whole number ≥ 1), date (default today; today or later, OD2), optional comments.
    Optional route values `stockId`, `shares`, `fundingAccountId` prefill the form (for L7); they never auto-submit.
  - On submit, fetch the quote again and use **that** price for the check and the record. If it differs
    from the price that was displayed, show the form again with "The price changed to $X. Please review
    and submit again." (keeps D8/Q33 honest without trusting a hidden price field).
  - Afford checks (OD1): the funding account must cover shares × price, and the investment account's cash must cover the $10 fee. Not enough → descriptive error, keep inputs, save nothing,
    `SendInsufficientFundsEmailAsync` (D2).
  - Show an order summary on the page before submitting: shares × price, $10 fee, total cost, balance after.
  - Save in one `SaveChangesAsync()` (§4.13): Withdraw transaction on the funding account
    (−shares × price, `Stock Purchase - Account [portfolio number]`), Fee transaction (−$10,
    `Fee: [TICKER]`, on the **investment account**, OD1), new StockHolding (portfolio, stock, PurchaseTransaction,
    FeeTransaction, shares, price, date). Update balances.
  - Buying a stock already owned → a new lot and a new fee (spec). Success → redirect to Portfolio/Details
    with a confirmation message; the new lot, value, and balanced status update.
- **Done when:**
  - [ ] mb buys 1 share of a stock with her portfolio cash $0 → insufficient-funds error + email, nothing saved.
  - [ ] cbaker buys 1 share of SPY from checking 2290000021 while his stock cash is only $1.00 → insufficient-funds error (the $10 fee can't be covered), nothing saved. After he transfers $100 from checking to his investment account, the same purchase works: checking drops by the price, the investment cash drops by $10, a new lot appears, and his status changes to BALANCED (AAPL + GME ordinary, SPY index fund, FLCEX mutual fund).
  - [ ] IRA accounts never appear in the funding list; a pending investment account can't buy.
  - [ ] Price API down → clear message, no purchase.

#### P3 - Sell stock (summary + confirm, FIFO) + lot details
- **Prompt:** "I am Preston. Do P3."
- **Files:** `PortfolioController` (Sell GET/POST, ConfirmSale POST, LotDetails), `Views/Portfolio/Sell.cshtml`,
  `Views/Portfolio/ConfirmSale.cshtml`, `Views/Portfolio/LotDetails.cshtml`, `SellStockViewModel`
- **Depends on:** P0, P1, S0, H0, OD2
- **Build:**
  - Sell page: table of the customer's stocks with remaining shares: stock name, purchase price of each
    lot, current price, transaction fee ($15), shares held. Pick a stock, number of shares (1 to shares
    held, whole numbers), and a sale date (default today).
  - Each lot has a "Details" link → LotDetails: price on the purchase date (PurchasePrice), current
    price, change per share ($ and %), and the gain/loss on the remaining shares.
  - POST Sell validates: shares in range; profile active; account active; current price available (D8);
    sale date not before the purchase date of any lot the FIFO sale will draw from (D3). Then show
    **ConfirmSale** (§4.11): stock name, shares sold, shares remaining after, $15 fee, proceeds
    (shares × current price), FIFO cost, and **net profit** = proceeds − cost − fee. Confirm / Cancel.
  - POST ConfirmSale re-checks everything, including cash + proceeds ≥ $15 (D7; if not → error +
    insufficient-funds email, nothing saved). Then in one save: Deposit on the portfolio (+proceeds,
    description with stock name, shares sold, each purchase price, current price, total gain/loss, D21),
    Fee (−$15, `Fee for sale of [TICKER]`), one StockSale row per lot drawn, **oldest lot first**,
    `Balance += proceeds − 15`. Original lots are never edited (remaining shares are calculated).
  - Redirect to `Portfolio/Details` with a confirmation message; value and balanced status update.
- **Done when:**
  - [ ] mb sells 2 AAPL (lots of 2 and 1) → the oldest lot drops to 0 and disappears; Deposit + Fee + StockSale rows exist; cash goes up by proceeds − $15.
  - [ ] Selling 3 AAPL draws 2 from lot 1 and 1 from lot 2 (two StockSale rows, one Deposit, one Fee).
  - [ ] Selling 0 or more shares than held → error. Sale date before the purchase date → error.
  - [ ] mb (cash $0) selling 1 share worth more than $15 succeeds (fee covered by proceeds, Q46).

#### P4 - Admin: approve / reject investment account applications
- **Prompt:** "I am Preston. Do P4."
- **Files:** `PortfolioController` (PendingApplications, Approve POST, Reject POST), `Views/Portfolio/PendingApplications.cshtml`
- **Build:** `[Authorize(Roles = "Admin")]` list of Pending investment accounts (customer name, email,
  account number, date if stored). Approve → Approved (buying unlocked). Reject → Rejected (customer may
  apply again, D10). Confirmation message. Heidi's admin home shows the count and links here.
- **Done when:**
  - [ ] A new investment application from S4 appears; approving it lets that customer reach Buy.

#### P5 - Admin: Process Investment Accounts (balanced-portfolio bonus)
- **Prompt:** "I am Preston. Do P5."
- **Files:** `PortfolioController.ProcessInvestmentAccounts` (POST), `Views/Portfolio/ProcessResults.cshtml`
- **Depends on:** P0, OD3 (`Bonus` transaction type must exist)
- **Build:** `[Authorize(Roles = "Admin")]` POST (the button lives on Heidi's admin home). For every
  approved investment account, **active or inactive** (D9): if `IsBalanced`, get every needed quote; if
  any is missing, skip that account and list it as "skipped: price unavailable" (never compute with $0).
  Bonus = `Math.Round(BONUS_RATE * (stockValue + Balance), 2)` → Bonus transaction (+bonus,
  `Balanced Portfolio Bonus`, date today) and `Balance += bonus`. Save. Results page: accounts processed,
  each bonus paid, and accounts skipped. Repeatable any time (Q32).
- **Done when:**
  - [ ] mb's portfolio gets 10% of (stock value + cash); cbaker's (unbalanced) gets nothing. Running it twice pays twice. (Bonus rows change graded data → re-seed afterward.)

#### P6 - Securities list, add security, stock types
- **Prompt:** "I am Preston. Do P6."
- **Files:** `StocksController` (Index, Create), `StockTypesController` (Index, Create), their views
- **Build:**
  - `Stocks/Index` (any signed-in user): every security with name, ticker, type, current price (+ "as of"
    or "Unavailable"), purchase fee $10, sale fee $15. Admins see an "Add Security" button.
  - `Stocks/Create` (Admin): ticker (required, saved uppercase, **must be unique**; check the database
    first and show a message), name (required), type (dropdown built from the StockTypes table with a
    SelectList helper). Optionally call `GetQuoteAsync` and warn if the ticker returns no price (Q30: real
    tickers). Confirmation message.
  - `StockTypes/Index` + `Create` (Admin): name required and unique (Q22: admins can add types). The
    five starting types come from the seed. No edit/delete for either.
- **Done when:**
  - [ ] Admin adds a new security with a real ticker → appears in the list and on the Buy page.
  - [ ] Duplicate ticker (e.g. `aapl`) → error message. Customers can't reach Create (Access Denied).
  - [ ] Admin adds a stock type → it appears in the Create dropdown.

#### P7 - (Extra credit, only after P0-P6 pass) AI Option 2: securities information chatbot
- **Prompt:** "I am Preston. Do P7."
- **Files:** `StocksController.Chat` (GET/POST), `Views/Stocks/Chat.cshtml`, `ChatViewModel`
- **Depends on:** H0 (IGeminiService), P0
- **Build:** a question box. Send the AI only app data: securities (name, ticker, type), current price +
  source + retrieved time (or "unavailable"), and fees ($10 purchase, $15 sale). Instructions: answer only
  from the given data; if a security isn't on the platform, say so; if data isn't available (past closing
  price, P/E ratio), say so and don't invent it; never give buy/sell recommendations; never perform
  transactions. Show price source and time with the answer. Label "AI-generated". Failure → friendly message.
- **Done when:**
  - [ ] "What is AAPL's price and fee?" → answer with price, source, time. "Tell me about TSLA" → not available on the platform.
  - [ ] "What was GOOG's P/E last quarter?" → says that information isn't available. "Should I buy GME?" → declines to recommend.

---

### Heidi: Admin, Employees, Disputes & the required AI feature

#### H0 - Services: Gemini and email (do this first; others depend on email)
- **Prompt:** "I am Heidi. Do H0."
- **Files:** `Services/IGeminiService.cs`, `Services/GeminiService.cs` (copied from HW6),
  `Services/IEmailService.cs`, `Services/EmailService.cs`, three lines in `Program.cs` (§5.4, ask first)
- **Build:**
  - Copy the HW6 Gemini files and fix the namespaces. Key from `Gemini:ApiKey`.
  - `EmailService` (adds `Team 7: ` to every subject; never throws):
    ```csharp
    using System.Net;
    using System.Net.Mail;

    namespace [ProjectName].Services
    {
        public class EmailService : IEmailService
        {
            private readonly IConfiguration _config;

            public EmailService(IConfiguration config)
            {
                _config = config;
            }

            public async Task SendEmailAsync(String strToEmail, String strSubject, String strBody)
            {
                //Spec: every email subject starts with the team number
                String strFullSubject = "Team 7: " + strSubject;

                try
                {
                    String strFrom = _config["Email:Address"];
                    String strPassword = _config["Email:Password"];

                    // NOT FROM CLASS: SmtpClient sends mail through the team's shared Gmail account (needs a Gmail app password).
                    using (SmtpClient client = new SmtpClient("smtp.gmail.com", 587))
                    {
                        client.EnableSsl = true;
                        client.Credentials = new NetworkCredential(strFrom, strPassword);
                        MailMessage message = new MailMessage(strFrom, strToEmail, strFullSubject, strBody + "\n\nLonghorn Bank & Trust (Team 7)");
                        await client.SendMailAsync(message);
                    }
                }
                catch (Exception ex)
                {
                    //an email problem must never stop a banking action; log it for the developer
                    Console.WriteLine("Email failed: " + ex.Message);
                }
            }
        }
    }
    ```
  - Temporary test action that sends "Say hello" to Gemini and one test email to the team inbox; remove it after.
- **Done when:**
  - [ ] Gemini replies; the test email arrives with subject starting `Team 7:`; a wrong email password logs an error without crashing.
  - [ ] No key or password appears in any file in git.

#### H1 - Admin home (tasks awaiting attention)
- **Prompt:** "I am Heidi. Do H1."
- **Files:** `AdminController.Index`, `Views/Admin/Index.cshtml`
- **Build:** `[Authorize(Roles = "Admin")]`. Cards with counts and links: pending large deposits
  (→ `Admin/PendingDeposits`), disputes awaiting review = status Submitted (→ `Disputes/Index`; this is the
  "message to all admins"), pending investment applications (→ `Portfolio/PendingApplications`).
  A **Process Investment Accounts** button (form POST to `Portfolio/ProcessInvestmentAccounts`, with a
  JavaScript confirm). Quick links to Customers, Employees, Accounts, Securities. (Counts are read-only queries.)
- **Done when:**
  - [ ] a.taylor logs in → this page shows 1 Submitted dispute (seed tx 10) and the correct pending counts.

#### H2 - Approve / reject large deposits
- **Prompt:** "I am Heidi. Do H2."
- **Files:** `AdminController` (PendingDeposits, ApproveDeposit POST, RejectDeposit POST), `Views/Admin/PendingDeposits.cshtml`
- **Depends on:** H0, S0, OD3 (Transaction approval status)
- **Build:** list every Pending deposit (initial deposits too) showing customer name, destination account
  name and full number, amount, customer-entered date (Q7). Approve → status Approved, `Balance += amount`,
  email "approved". Reject (optional comment) → status Rejected, balance unchanged, email "rejected" with the
  comment. Works even if the account is inactive or the profile is disabled (Q58). Confirmation message.
- **Done when:**
  - [ ] A $5,000 deposit from L3 → approve → balance rises by $5,000, email sent, disappears from the list.
  - [ ] Reject → balance unchanged, status Rejected on the transaction detail page, email sent.

#### H3 - Customer dispute form
- **Prompt:** "I am Heidi. Do H3."
- **Files:** `DisputesController.Create` (GET/POST), `Views/Disputes/Create.cshtml`, `DisputeCreateViewModel`
- **Depends on:** L2 (links here), S0
- **Build:** `[Authorize(Roles = "Customer")]`. GET takes `transactionId`, shows the transaction's
  number, date, type, description, and amount. Same eligibility rules as L2's button (D14) are re-checked
  in the controller. Form, **all required**: comments (textarea), correct amount, delete this transaction?
  (`Boolean?` + `[Required]`, Yes/No radios). Incomplete → validation messages. Save the Dispute: status
  Submitted, submitted by the current user, linked to the transaction, no resolver yet. Confirmation
  message, then the transaction detail page shows the dispute (read-only).
- **Done when:**
  - [ ] cbaker disputes tx 14 → status Submitted, visible on the detail page, appears on the admin list and admin home count.
  - [ ] Missing any field → error. Tx 10 (already Submitted) → refused even by typing the URL. Another customer's transaction → Error view.

#### H4 - REQUIRED AI feature: Dispute-Writing Assistant (AI Option 1)
- **Prompt:** "I am Heidi. Do H4."
- **Files:** `DisputesController.GenerateDraft` (POST), `Views/Disputes/Create.cshtml` (AI section)
- **Depends on:** H0, H3
- **Build** (spec "AI-Powered Features" + AI Integration slides: Enter → Generate → Review → Confirm):
  - On the dispute form, a "Help Me Write My Dispute" section: a short textarea "Briefly describe the
    problem" and a **Generate Draft** button that posts to `GenerateDraft` with everything already entered.
  - `GenerateDraft` (`[Authorize(Roles = "Customer")]`): re-check ownership and eligibility; require a
    description of reasonable length; build the prompt from **only** the transaction facts (type, date,
    amount, description) and the customer's text. No names, account numbers, or personal data.
    Constraints: use only the provided facts, describe the discrepancy as the customer's claim, don't
    promise a refund, don't decide the correct amount, return one short paragraph only.
  - Return the Create view with the draft placed in the comments textarea, labeled
    "AI-generated draft - please review and edit before submitting", and all other inputs preserved.
    The customer can edit, discard, or write their own. The customer still fills in the correct amount
    and delete choice and clicks Submit; **the AI never submits, changes the transaction, or decides anything**.
  - Show "Generating draft..." and disable the button while waiting (§4.15). Failures (bad key, limit,
    empty reply) → the friendly message from §4.14, inputs kept, no crash.
  - Write a short test log (5+ cases: normal, vague input, amount mismatch, AI unavailable, another
    customer's transaction) so the team can show it was tested (spec + Q105).
- **Done when:**
  - [ ] A real Gemini draft appears, labeled, editable; nothing is saved until Submit.
  - [ ] The draft doesn't invent amounts or facts that weren't provided.
  - [ ] Wrong API key → friendly message, typed text still there.
  - [ ] A customer can't generate a draft for someone else's transaction (URL tampering) → Error view.

#### H5 - Admin: dispute list + resolve disputes
- **Prompt:** "I am Heidi. Do H5."
- **Files:** `DisputesController` (Index, Resolve GET/POST), `Views/Disputes/Index.cshtml`, `Views/Disputes/Resolve.cshtml`, `DisputeResolveViewModel`
- **Depends on:** H0, S0 (`GetSignedAmount`). **First step:** add `Accepted = 1` to
  `Models/DisputeStatus.cs` (OD3, ask first; keep Submitted = 0, Rejected = 2, Adjusted = 3). Heidi owns this file.
- **Build:**
  - Index: current (Submitted) disputes by default; "View All Disputes" (`showAll=true`) includes resolved
    ones. Columns: customer first and last name, customer number, transaction (`#[ID] - [Type]: [Description]`),
    transaction amount, correct amount (customer's), status, link to Resolve.
  - Resolve page: customer comment, actual amount, customer's correct amount, delete requested, link to the
    transaction detail. Admin chooses **Accept / Reject / Adjust** (adjust requires a new amount) and may add a comment.
  - Accept: amount = customer's correct amount (keep the transaction's direction: money-out stays negative).
    If delete was requested → `IsActive = false` and reverse its effect on the balance instead.
    Adjust: amount = admin's amount. Balance change = new signed amount − old signed amount (D14, §3.1).
    For a transfer half, update the linked transaction (opposite sign) and its account balance too (Q80-Q88).
    Changed transactions get the `Dispute Accepted ` / `Dispute Adjusted ` prefix, only one prefix ever (Q79).
    Reject: nothing changes, no prefix (Q78).
  - Set status, admin comment, and resolved-by = current admin. Email the customer every time (rejections
    include the admin comment). Confirmation message. If a change would make a balance negative, show a
    warning on the confirmation (admin decision, allowed).
- **Done when:**
  - [ ] Index shows seed dispute on tx 10 by default; View All also shows tx 7 (Adjusted) and tx 14 (Rejected).
  - [ ] Accept on tx 10 ($578.12 → $300) → amount $300, description starts `Dispute Accepted`, cbaker's checking rises by $278.12, admin comment + admin email shown on the detail page, email sent; cbaker can't dispute it again.
  - [ ] Adjust on a transfer half → both linked transactions and both balances change.
  - [ ] Reject → no change; customer can file a new dispute (new row). (Re-seed afterward.)

#### H6 - Employee home + manage customers
- **Prompt:** "I am Heidi. Do H6."
- **Files:** `EmployeesController.Home`, `Views/Employees/Home.cshtml`, `CustomersController` (all actions), `Views/Customers/*`, `CustomerEditViewModel`, `ResetPasswordViewModel`
- **Depends on:** S0
- **Build:** `[Authorize(Roles = "Employee,Admin")]`.
  - Employee home: links to Customers, Find Account (`Transactions/Lookup`), My Profile.
  - `Customers/Index`: every customer (`GetUsersInRoleAsync("Customer")`) with a search box (name or email),
    showing name, email, phone, Enabled/Disabled.
  - `Customers/Details`: profile + their accounts (masked or full is fine here; employee page → full)
    with links to `Transactions/AccountDetail/{id}` or `Portfolio/Details/{id}`.
  - `Customers/Edit`: same fields a customer can edit (first, last, middle initial, street, city, state, ZIP,
    phone), not email or birthday (spec: same as customer side).
  - `Customers/ResetPassword`: new password twice, **no old password** (§4.12 remove/add).
  - `Customers/ToggleActive` (POST): enable/disable the profile (D12). Data is preserved.
- **Done when:**
  - [ ] t.jacobs finds cbaker by last name, edits his phone, resets his password (cbaker can log in with it).
  - [ ] Disabling cbaker → he can log in and view but every change action is refused; enabling restores it.
  - [ ] Customers get Access Denied on every Customers page. (Re-seed afterward.)

#### H7 - Admin: manage employees
- **Prompt:** "I am Heidi. Do H7."
- **Files:** `EmployeesController` (Index, Create, Edit, ResetPassword, ToggleActive), `Views/Employees/*`, `EmployeeCreateViewModel`, `EmployeeEditViewModel`
- **Build:** `[Authorize(Roles = "Admin")]` (only admins create employees, spec).
  - Index: all employees and admins with role and Active/Terminated.
  - Create: first name, middle initial, last name, street, city, state, ZIP, phone, email, password, role
    (Employee or Admin). Email must not already be used by any user (spec: one email = one role).
  - Edit: every field **except email** (spec). ResetPassword: no old password needed.
  - ToggleActive (POST): Terminate (IsActive = false; data kept; S2 blocks their login) or Rehire
    (reactivate the same user, Q71). Confirmation messages.
- **Done when:**
  - [ ] a.taylor creates an employee who can log in and reach the Employee home.
  - [ ] Terminating t.jacobs → he sees the blocked message at login; rehiring restores access. (Re-seed afterward.)
  - [ ] Employees (non-admin) get Access Denied at `/Employees/Index`.

---

### 7.5 Team tasks before submission (Sunday Dec 6 - Monday Dec 7 noon; Sadien leads, everyone helps)

1. **Freeze features.** Everyone merges to `main`; `dotnet build` passes on a fresh pull.
2. **Full run-through** with §8 as the checklist, one role at a time (customer, employee, admin). Each
   member tests pages they did **not** build.
3. **Deploy** to Azure (same steps as HW3-HW6). In App Service configuration add `Gemini__ApiKey`,
   `Email__Address`, `Email__Password`, `StockApi__ApiKey`. Test the AI feature, emails, and stock prices
   **on the live site** (Q109: check network permissions if they work locally only).
4. **Restore seed-only data** (ask before every database command): clear the Azure database with the
   course script from Q103 (or recreate the database), run `dotnet ef database update`, then run the Seed
   page in order. Verify counts in Azure Query Editor: 51 customers, 22 employees, 28 accounts, 21 stocks,
   28 transactions, 8 StockHoldings, 3 disputes, 0 StockSales, and no extra users (§3.1).
5. Log in once as a customer, an employee, and an admin on the live site **without changing anything**.
6. Zip the project **without secrets** (check for keys in `appsettings*.json` and code). Submit the site link
   and zip on Canvas before **12:00 noon Monday Dec 7**. No changes after submission (Q110). Keep Azure
   running until at least Dec 15 (Q128).
7. Prepare a short list of extra features (L7, P7, anything else) to show the grader at the end (Q122), and
   be ready to explain how the AI feature works and how it was tested (Q105).

---

## 8. Requirements coverage checklist (spec + Q&A → task)

Use this as the final test script (§7.5) and to confirm nothing was missed. Every line must work in the browser.

| Spec area | Requirement | Task |
|---|---|---|
| Customer | Login with email + password; login required for account pages | S2, all `[Authorize]` |
| Customer | Visitors see a welcome page advertising products, with a link to apply | S1 |
| Customer | After login, customer goes to a page listing their accounts | S2, S5 |
| Create profile | First, last, street, city, state, ZIP, email, password, phone, birthday required; MI optional | S2 |
| Create profile | Must apply for a product after creating a profile, and before doing anything else on later logins | S2, S5 (gate used by L1-L5, P1-P3) |
| Manage profile | View all info (no password); edit names, MI, address, city, state, ZIP, phone; not birthday/email | S3 |
| Manage profile | Change password with old password + new twice | S3 |
| Customer home | All accounts: name, type, last 4 digits only, balance; default names unless renamed; link to detail page | S5 |
| Customer home | Rename any active account; number never changes | S6 |
| Account types | Checking, savings (unlimited); one IRA; one investment account; default names | S4, D10, D25 |
| Account numbers | 10 digits, start 2290000001, unique, system-assigned, +1 | S0, S4 |
| IRA | Contribute only if ≤ 70 (inclusive) and within $5,000 total; transfers out don't reset the limit | L0, L3, L5, S4 |
| IRA | Over limit → descriptive error + auto-adjust / edit / cancel | L3, L5, S4 |
| IRA | Qualified (≥ 65) no fee/no cap; unqualified max $3,000 + $30 fee, customer chooses add-on vs. included; fee is a separate Fee transaction | L4, L5 |
| Investment | Cash portion and stock portion listed separately; total value = sum; total fees shown | P1 |
| Investment | Starting types Ordinary, Index Fund, ETF, Mutual Fund, Futures; admins add types and securities | P6 |
| Investment | Customers open an investment account from their home page; admin approval required before buying | S4, S5, P4 |
| Investment | Balanced/unbalanced status at top of portfolio page; balanced = 2+ ordinary, 1+ index, 1+ mutual | P0, P1 |
| Applying | Initial deposit for checking/savings/IRA; any amount valid; ≥ $5,000 needs admin approval | S4, D1 |
| Applying | Confirmation message + confirmation email | S4 |
| Applying | Account detail shows available balance (no pending) and pending deposits | L1 |
| Active/inactive | Only admins change account status on a separate page; customers can't reactivate | S7, D11 |
| Transactions | Every transaction has a customer-entered date (default today) and an optional description | L3, L4, L5, P2, P3 |
| Transaction detail | Number, amount, date, type, account(s) with number and name, comments, dispute status if disputed; dispute option | L2 |
| Search | Description, type (dropdown), amount range, transaction number, date range, any combination | L1 |
| Search | Results show number, type, description, amount (in that order); "Displaying X of Y Transactions"; link to detail | L1 |
| Search | Sort asc/desc by number, type, description, amount, date, chosen on the search page | L1 |
| Deposits | Dedicated page; choose account and amount; > 0; ≥ $5,000 pending admin approval | L3 |
| Withdrawals | Dedicated page; amount ≤ balance; IRA rules apply | L4 |
| Transfers | Between checking, savings, IRA, investment cash; two Transfer transactions with spec descriptions | L5 |
| Transfers | Dropdowns show name, masked number, balance; customer date; IRA limit applies; confirm/cancel page | L5 |
| Transfers | Overdraft/insufficient funds → error, nothing recorded | L5, D2 |
| Buy stock | Only after approved investment account; see name, ticker, type, price, fees; see funding accounts and balances | P2 |
| Buy stock | Fund from one checking/savings or portfolio cash; never an IRA; whole shares; can't overspend | P2 |
| Buy stock | $10 fee per purchase as separate Fee `Fee: [TICKER]` on the investment account; withdrawal `Stock Purchase - Account [number]`; date required | P2, OD1 |
| Buy stock | Error message if not enough money; confirmation; return to portfolio showing the new stock, value, status | P2 |
| Buy stock | Repeat purchases of the same stock are separate lots with separate fees | P2 |
| Sell stock | Pick from a table (name, purchase price, current price, fee, shares held); sell 1-all whole shares | P3 |
| Sell stock | Live price; details per stock (purchase-date price and change); sale date not before purchase | P3 |
| Sell stock | Summary page (stock, shares sold, remaining, fees, net profit) with confirm/cancel; redirect to portfolio | P3 |
| Sell stock | Deposit with full description; $15 fee `Fee for sale of [TICKER]`; sold-out lots disappear; oldest lot first; value + status update | P3 |
| Prices | Live/near-live price service; failure handled without crashing (Q23) | P0 |
| Disputes | Dispute any own transaction from its detail page; comments + correct amount + delete request all required | L2, H3 |
| Disputes | Status Submitted; confirmation; shown on detail page; customer can't edit; in-system message to admins | H3, H1 |
| Disputes | Statuses Submitted, Accepted, Rejected, Adjusted displayed | L2, H5 |
| Email | Account created; large deposit decision; dispute resolved; overdraft/insufficient funds; subject `Team 7: ` | H0, S4, H2, H5, L4, L5, P2, P3 |
| Employee | Separate email per role; customers never see employee pages | S2, role attributes |
| Employee | Edit own address, phone, password (old password required) | S3 |
| Employee | Edit any customer profile, change customer password without old one, enable/disable profiles | H6 |
| Employee | Search transactions like customers; view transaction detail; can't dispute | L1, L2, L6 |
| Admin | Home screen with tasks: approve large deposits, resolve disputes (+ pending investment applications, Q37) | H1 |
| Admin | Dispute list (name, customer number, transaction, amount, correct amount); resolved hidden unless "view all" | H5 |
| Admin | Accept/reject/adjust with comment; comment + admin email on detail page; prefix; emails; linked transfers updated | H5 |
| Admin | Approve/reject deposits ≥ $5,000 with email | H2 |
| Admin | Create employees; terminate (kept, blocked at login with message); rehire; edit all fields but email; reset passwords | H7, S2 |
| Admin | Process Investment Accounts button: 10% bonus to balanced portfolios, Bonus transaction, confirmation | H1, P5 |
| Admin | Add new stocks: ticker (unique), type (dropdown), name; confirmation | P6 |
| Admin | Activate/deactivate any account on a separate page | S7 |
| AI | At least one AI feature that really calls AI at runtime, labeled, safe, failure-tolerant, key kept private | H4 (required), L7, P7 (extra) |
| Data | Only seed data at grading; no deletes anywhere (inactive instead) | §7.5, D16 |
| General | Mobile-responsive layout; works on the deployed Azure site | S0, §7.5 |

---

## 9. Commands (run from the folder that contains the .csproj)

```
dotnet build
dotnet run                                  # then open the site in the browser
dotnet ef migrations add P2_<Name>_<Change> # ask first; one person at a time
dotnet ef database update                   # ask first
dotnet user-secrets list                    # check which secrets are set (never paste values into chat)
```

---

## 10. Reference files

- `docs/seed-data/*.csv` - cleaned copy of "Seeding Data - Longhorn Bank V2.xlsx" (dates yyyy-MM-dd, money
  rounded to 2 decimals). Source of truth for every seeded value.
- `docs/reference/` - corrected ERD, ERD corrections guide, wireframes, process flow, and the Milestone 3
  Q&A answer sheet if the team adds them. Copy the Q&A (`project_details.pdf`) and the spec
  (`Longhorn_Bank_Project.docx`) here so they can be read during a session.
- Course examples to copy patterns from: the Identity Template, the RelationalDataDemo repo
  (github.com/UTexasMIS333K-PracticeCode/RelationalDataDemo), the SearchPractice repo, and each member's
  HW4 (search, Identity, seeding), HW5 (relational data, route values, hidden fields), and HW6 (Gemini service).
