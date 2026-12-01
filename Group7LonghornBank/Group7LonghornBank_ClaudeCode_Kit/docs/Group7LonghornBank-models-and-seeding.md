# Group7LonghornBank - Models and Seeding

Due: Fri, Nov 20, 2026. Submit a zip of the project (URL optional). One submission per team.

Assignment: create all model classes, seed the data, and create views that display all the data.

Grading (deductions):
- Missing a table/entity (list view): -10 points
- Incorrect number of rows/records: -5 points
- Missing a variable/column: -1 point

So the three things that matter most: every entity has a list view, every table has exactly the
seeded number of rows, and every seeded column appears as a property and on its list view.

## Definition of done

1. All 8 corrected-ERD entities exist as model classes, and `AppUser` has the ERD's user fields.
2. A migration creates all tables in the Azure database.
3. The Seed page (`/Seed/Index`) loads all seed data, in order, with the exact counts below.
4. Every table has a read-only list view, reachable from a "Seed Data" dropdown in the navbar.
5. Each list view shows a record count and every seeded column.

## Expected counts (check these against the database at the end)

| Table / list view | Rows | Source |
|---|---|---|
| Customers (AppUser, UserType = Customer) | 51 | Customers.csv |
| Employees (AppUser, UserType = Employee or Admin) | 22 (10 Employee, 12 Admin) | Employees.csv |
| AspNetUsers total | 73 | both sheets, nothing else |
| Roles | 3 (Customer, Employee, Admin) | |
| StockTypes | 5 | distinct values in Stocks.csv `StockType` |
| Stocks | 21 | Stocks.csv |
| Accounts | 28 (9 Checking, 10 Savings, 4 IRA, 5 Stock) | Accounts.csv |
| Transactions | 28 (IDs 1-28) | Transactions.csv |
| StockHoldings | 8 | StockTrans.csv |
| StockSales | 0 (table and list view must still exist) | none |
| Disputes | 3 | Disputes.csv |

---

## Phase 0 - Inspect and report (no code changes)

1. Read: `Program.cs`, `DAL/AppDbContext.cs`, `Models/AppUser.cs`, `Controllers/SeedController.cs`,
   `Views/Seed/Index.cshtml`, every file in `Seeding/`, `Views/Shared/_Layout.cshtml`, and the `.csproj`
   (target framework and EF Core version).
2. Report back in plain language:
   - what the template already gives us and the project's namespace
   - where the Identity password options are set
   - every place a role name appears (search for `"Admin"`, `"admin"`, `"Customer"`, `"customer"`)
   - which sample users and roles the template seeds today (these must be replaced)
   - any existing model classes or migrations that overlap with this milestone
3. Summarize the Decisions table at the bottom of this file in a few lines and ask the user to
   confirm or change any of them. Wait for "continue".

## Phase 1 - Enums, model classes, DbContext, migration

### Enums (in `Models/`, one file each)

```csharp
public enum UserType { Customer, Employee, Admin }
public enum AccountType { Checking, Savings, IRA, Stock }
public enum ApprovalStatus { Pending, Approved, Rejected }
public enum TransactionType { Deposit, Withdraw, Transfer, Fee }
public enum DisputeStatus { Submitted, Rejected, Adjusted }
```

StockType is a table, not an enum, because admins can add new stock types.

### AppUser (extend the template's class; it inherits from IdentityUser)

| ERD field | C# property | Type | Notes |
|---|---|---|---|
| UserID | inherited `Id` | string | Identity's key. Do not rename. |
| Email | inherited `Email` and `UserName` | string | UserName = Email (the login). |
| FirstName | `FirstName` | string, [Required] | template may already have it |
| MiddleInitial | `MiddleInitial` | string?, [StringLength(1)] | blank for 5 customers and 3 employees |
| LastName | `LastName` | string, [Required] | template may already have it |
| Street | `Street` | string, [Required] | seed column `Address` |
| City | `City` | string, [Required] | |
| State | `State` | string, [Required] | |
| Zip | `Zip` | string, [Required] | string, not int |
| PhoneNumber | inherited `PhoneNumber` | string | seed column `Phone` |
| Birthday | `Birthday` | DateTime? | customers only; Employees.csv has no birthday |
| UserType | `UserType` | UserType enum | |
| IsActive | `IsActive` | bool | |
| Password | inherited `PasswordHash` | string | set through UserManager; never displayed |

Navigation properties on AppUser (each needs `[InverseProperty]` because Account and Dispute
point at AppUser twice):
- `List<Account> Accounts` -> `[InverseProperty(nameof(Account.User))]`
- `List<Account> AccountsReviewed` -> `[InverseProperty(nameof(Account.ReviewedBy))]`
- `List<Dispute> DisputesSubmitted` -> `[InverseProperty(nameof(Dispute.SubmittedBy))]`
- `List<Dispute> DisputesResolved` -> `[InverseProperty(nameof(Dispute.ResolvedBy))]`

Calculated: `FullName` (get-only: first, middle initial if any, last).

### StockType

| Property | Type | Notes |
|---|---|---|
| StockTypeID | int | PK |
| TypeName | string, [Required] | |
| Stocks | List<Stock> | navigation |

### Stock

| Property | Type | Notes |
|---|---|---|
| StockID | int | PK |
| StockTypeID | int | FK |
| StockType | StockType | navigation |
| Ticker | string, [Required] | unique: `[Index(nameof(Ticker), IsUnique = true)]` on the class |
| StockName | string, [Required] | seed column `Name` |
| StockHoldings | List<StockHolding> | navigation |

No price column: current prices come from a web service in a later milestone.

### Account

| Property | Type | Notes |
|---|---|---|
| AccountID | int | PK, internal only |
| AccountNumber | long | unique index; `long` because 2290000001 doesn't fit in `int` |
| AccountName | string, [Required] | |
| AccountType | AccountType enum | exact workbook values |
| Balance | decimal(18,2) | stored, not calculated (Decision D2) |
| ApprovalStatus | ApprovalStatus? | null = no approval needed (Decision D4) |
| IsActive | bool | |
| UserID | string | FK to AppUser, `[ForeignKey(nameof(User))]` |
| User | AppUser | navigation (owner) |
| ReviewedByUserID | string? | FK to AppUser; not on the ERD (Decision D3) |
| ReviewedBy | AppUser? | navigation (admin who approved) |
| Transactions | List<Transaction> | navigation |
| StockHoldings | List<StockHolding> | navigation |

### Transaction

| Property | Type | Notes |
|---|---|---|
| TransactionID | int | PK; doubles as the transaction number shown to users |
| AccountID | int | FK |
| Account | Account | navigation |
| LinkedTransactionID | int? | FK to Transaction; only the two halves of a transfer fill it |
| LinkedTransaction | Transaction? | navigation, `[ForeignKey(nameof(LinkedTransactionID))]` |
| Amount | decimal(18,2) | seeded exactly as in the CSV, sign included (Decision D6) |
| TransactionDate | DateTime? | null for blank workbook dates |
| TransactionType | TransactionType enum | exact workbook values |
| Description | string? | blank in many seed rows |
| ApprovalStatus | ApprovalStatus | (Decision D8) |
| IsActive | bool | |
| Comments | string? | seed column `TransactionComments` |
| Disputes | List<Dispute> | navigation |

Calculated: `CurrentDisputeStatus` (get-only, `DisputeStatus?`): the status of the newest dispute
(highest DisputeID), or null if none. This is how the seed's `DisputeStatus` column gets displayed
(Decision D10).

Do not add collection navigations from Transaction back to StockHolding or StockSale. Keeping those
relationships one-directional (with `[ForeignKey]` on the StockHolding/StockSale side) avoids the
"which navigation pairs with which key" problem.

### StockHolding (one row per purchase; never edited after it's created)

| Property | Type | Notes |
|---|---|---|
| StockHoldingID | int | PK |
| AccountID | int | FK to the investment account |
| Account | Account | navigation |
| StockID | int | FK |
| Stock | Stock | navigation |
| PurchaseTransactionID | int | FK to Transaction: the Withdrawal that paid for the shares |
| PurchaseTransaction | Transaction | navigation, `[ForeignKey(nameof(PurchaseTransactionID))]` |
| FeeTransactionID | int | FK to Transaction: the $10 Fee |
| FeeTransaction | Transaction | navigation, `[ForeignKey(nameof(FeeTransactionID))]` |
| SharesPurchased | int | |
| PurchasePrice | decimal(18,2) | price per share |
| PurchaseDate | DateTime | |
| StockSales | List<StockSale> | navigation |

Calculated: `SharesRemaining` = SharesPurchased minus the sum of `StockSales.SharesSold`
(the ERD feedback removed the stored SharesHeld column).

### StockSale (one row per lot touched by a sale; no seed rows)

| Property | Type | Notes |
|---|---|---|
| StockSaleID | int | PK |
| StockHoldingID | int | FK |
| StockHolding | StockHolding | navigation |
| SaleTransactionID | int | FK to Transaction: the sale's Deposit |
| SaleTransaction | Transaction | navigation, `[ForeignKey(nameof(SaleTransactionID))]` |
| SaleFeeTransactionID | int | FK to Transaction: the $15 Fee |
| SaleFeeTransaction | Transaction | navigation, `[ForeignKey(nameof(SaleFeeTransactionID))]` |
| SharesSold | int | |
| SalePrice | decimal(18,2) | |
| SaleDate | DateTime | |

### Dispute

| Property | Type | Notes |
|---|---|---|
| DisputeID | int | PK |
| TransactionID | int | FK |
| Transaction | Transaction | navigation |
| SubmittedByUserID | string | FK to AppUser |
| SubmittedBy | AppUser | navigation, `[ForeignKey(nameof(SubmittedByUserID))]` |
| ResolvedByUserID | string? | FK to AppUser; empty while status is Submitted |
| ResolvedBy | AppUser? | navigation, `[ForeignKey(nameof(ResolvedByUserID))]` |
| CustomerComment | string, [Required] | seed column `DisputeDescription` |
| CorrectAmount | decimal(18,2) | |
| DeleteRequested | bool | |
| DisputeStatus | DisputeStatus enum | seed column `Status` |
| AdminComment | string? | |

### AppDbContext changes

- Add DbSets: `StockTypes`, `Stocks`, `Accounts`, `Transactions`, `StockHoldings`, `StockSales`, `Disputes`.
  No DbSet for AppUser.
- Keep the template's existing `OnModelCreating` lines (the Azure Basic tier settings and
  `base.OnModelCreating(builder)`).
- After `base.OnModelCreating(builder)`, set every foreign key on our own classes to Restrict. Several
  tables point at the same table twice, which makes SQL Server refuse cascade deletes ("multiple
  cascade paths"), and the spec never allows deleting records anyway:

```csharp
// Our tables never delete rows, and some point at the same table twice
// (StockHolding -> Transaction, Dispute -> AppUser), which SQL Server can't cascade.
// Restrict = the database refuses deletes that would orphan related rows.
foreach (var foreignKey in builder.Model.GetEntityTypes()
             .Where(e => e.ClrType.Namespace == typeof(Account).Namespace)
             .SelectMany(e => e.GetForeignKeys()))
{
    foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
}
```

(The namespace filter leaves Identity's own tables alone.)

### Build and migrate

1. `dotnet build` with no errors and no "decimal precision" warnings.
2. `dotnet ef migrations add AddBankModels`, then show the user the list of tables and columns the
   migration creates.
3. Ask before running `dotnet ef database update`.
4. Ask the user to confirm in Azure Query Editor that these tables exist: AspNetUsers (with the new
   columns), StockTypes, Stocks, Accounts, Transactions, StockHoldings, StockSales, Disputes.

## Phase 2 - Seeding

### Identity password options (Program.cs)

The seed passwords are short lowercase words, and one is all digits ("666666", stored as a number
in Excel; seed it as the string "666666"). With the template's stricter rules, user creation fails.
Find where the template sets password options and change them to:

```csharp
options.Password.RequiredLength = 6;
options.Password.RequireDigit = false;
options.Password.RequireLowercase = false;
options.Password.RequireUppercase = false;
options.Password.RequireNonAlphanumeric = false;
options.Password.RequiredUniqueChars = 1;
```

Also make sure `options.User.RequireUniqueEmail = true;` is set. Tell the user exactly what changed.

### Seed order (the buttons on /Seed/Index, top to bottom)

1. Seed Roles
2. Seed Users (customers and employees)
3. Seed Stock Types
4. Seed Stocks
5. Seed Accounts
6. Seed Transactions
7. Seed Stock Holdings
8. Seed Disputes

Each step depends on the ones above it (accounts need users, holdings need transactions).

### Rules for every seeding class

- Read values from `docs/seed-data/*.csv` while writing the code, and hard-code them in the C#
  seeding class (like the course's SeedMovies.cs). Do not read CSV files at runtime: they won't be
  deployed to Azure.
- Running a seed button twice must not create duplicates. Skip a row if a record with the same
  natural key exists (Email for users, TypeName, Ticker, AccountNumber). For Transactions, Stock
  Holdings, and Disputes (no natural key), skip the whole step if the table already has rows.
- Look users up by email in a case-insensitive way (`_userManager.FindByEmailAsync(email)`), because
  sheets mix capitalization (for example `Dixon@aool.com`, `nelson.Kelly@aool.com`).
- Check every `IdentityResult`. If creating a user or adding a role fails, throw an exception that
  names the email and lists the errors, so the Seed page shows what went wrong.
- Wrap each step in the same try/catch and error display the template's SeedController already uses.

### SeedRoles

Create exactly `Customer`, `Employee`, `Admin`. Replace the template's roles, and update every role
string found in Phase 0 to this capitalization.

### SeedUsers

- Remove the template's sample users (for example admin@example.com). Only seed-data users may exist.
- Customers.csv (51 rows): UserType = Customer, role Customer.
- Employees.csv (22 rows): `EmpType` Employee -> UserType Employee, role Employee;
  `EmpType` Admin -> UserType Admin, role Admin.
- UserName and Email = `EmailAddress` exactly as written in the sheet.
- Set EmailConfirmed the same way the template's SeedUsers.cs does.

| Seed column (Customers.csv) | Property | Seed column (Employees.csv) |
|---|---|---|
| EmailAddress | Email, UserName | EmailAddress |
| Password | password passed to `CreateAsync` | Password |
| FirstName | FirstName | FirstName |
| LastName | LastName | LastName |
| MI | MiddleInitial (blank -> null) | MI |
| Address | Street | Address |
| City | City | City |
| State | State | State |
| ZipCode | Zip | ZipCode |
| Phone | PhoneNumber | Phone |
| DOB | Birthday | (none -> null) |
| (none) | UserType = Customer | EmpType |
| IsActive (1) | IsActive = true | IsActive (1) |

### SeedStockTypes (5 rows)

In this order, spelled exactly as in Stocks.csv: `Ordinary`, `ETF`, `Futures`, `Mutual Fund`, `Index Fund`.

### SeedStocks (21 rows)

`TickerSymbol` -> Ticker, `Name` -> StockName, `StockType` -> look up StockType by TypeName.

### SeedAccounts (28 rows)

| Seed column | Property | Rule |
|---|---|---|
| AccountNo | AccountNumber | exact value |
| Customer | UserID | look up the user by email |
| AccountName | AccountName | exact text |
| Type | AccountType | exact workbook values: Checking, Savings, IRA, or Stock |
| Balance | Balance | exact value, 2 decimals |
| Approved | ApprovalStatus | `1` -> Approved; blank -> null |
| Reviewer | ReviewedByUserID | `Jason White` -> user `j.white@longhornbank.neet`; blank -> null |
| IsActive | IsActive | 1 -> true |

(In the spreadsheet, Approved and Reviewer are formulas: Approved is 1 whenever Type is Stock, and
Reviewer is "Jason White" whenever Approved is 1.)

### SeedTransactions (28 rows)

Transaction IDs must equal the spreadsheet `ID` column, because disputes and stock holdings refer
to transactions by number, and graders will look up transactions by number. SQL Server assigns IDs
itself, so:

- Only run when the Transactions table is empty.
- Add the rows in ID order and call `SaveChanges` after **each** row (a single batched save does not
  guarantee the order SQL Server hands out IDs).
- After saving, check that every saved TransactionID equals its spreadsheet ID. If any don't match,
  throw an error saying the database needs to be recreated, and tell the user. Don't try to repair
  it. (This happens if a failed earlier attempt used up some IDs. The fix is to drop and recreate the
  database, which requires the user's permission.)

| Seed column | Property | Rule |
|---|---|---|
| ID | TransactionID | must match after saving (see above) |
| User | (not stored) | the owner comes from Account.User; show it on the list view |
| Type | TransactionType | exact workbook values: Deposit, Withdraw, Transfer, or Fee |
| Description | Description | blank -> null; text exactly as written |
| Account | AccountID | look up the account by AccountNumber |
| Amount | Amount | exact value, sign included |
| Date | TransactionDate | rows 27 and 28 are blank -> null |
| DisputeStatus | (not stored) | comes from the Disputes table (Decision D10) |
| TransactionComments | Comments | blank -> null |
| (none) | ApprovalStatus | Approved for all 28 (Decision D8) |
| (none) | IsActive | true |

After all 28 are saved, link the transfer pairs in both directions and save (Decision D9):
4 <-> 5, 8 <-> 9, 11 <-> 12.

### SeedStockHoldings (8 rows)

Each StockTrans.csv row is one purchase. It was matched to its Withdrawal and Fee transactions by
owner, funding account, shares x price = withdrawal amount, and the ticker in the fee description.
Use this table exactly:

| # | Stock account | Ticker | SharesPurchased | PurchasePrice | PurchaseDate | PurchaseTransactionID | FeeTransactionID | Funding account (check) |
|---|---|---|---|---|---|---|---|---|
| 1 | 2290000024 | AAPL | 10 | 145.03 | 2026-04-01 | 13 | 14 | 2290000021 |
| 2 | 2290000024 | GME | 5 | 321.36 | 2026-04-03 | 15 | 16 | 2290000024 |
| 3 | 2290000024 | FLCEX | 2 | 18.10 | 2026-04-28 | 17 | 18 | 2290000024 |
| 4 | 2290000009 | AAPL | 2 | 100.00 | 2026-03-05 | 19 | 20 | 2290000009 |
| 5 | 2290000009 | GOOG | 2 | 80.00 | 2026-03-06 | 21 | 22 | 2290000009 |
| 6 | 2290000009 | SPY | 1 | 300.00 | 2026-03-07 | 23 | 24 | 2290000009 |
| 7 | 2290000009 | FLCEX | 1 | 15.00 | 2026-03-08 | 25 | 26 | 2290000009 |
| 8 | 2290000009 | AAPL | 1 | 150.00 | 2026-03-08 | 27 | 28 | 2290000009 |

The stock account is the portfolio owner's Stock account (cbaker -> 2290000024,
mb@aool.com -> 2290000009). The funding account column is only for checking your work: it must equal
the PurchaseTransaction's account. All StockTrans rows are purchases, so no StockSale rows are seeded.

### SeedDisputes (3 rows)

| Seed row | TransactionID | SubmittedBy | CorrectAmount | CustomerComment | DisputeStatus |
|---|---|---|---|---|---|
| 1 | 10 | cbaker@freezing.co.uk | 300.00 | I don’t remember buying so many snacks | Submitted |
| 2 | 7 | cbaker@freezing.co.uk | 2000.00 | I deposited more than $1,600 | Adjusted |
| 3 | 14 | cbaker@freezing.co.uk | 0.00 | Remove my fee! | Rejected |

All three: ResolvedByUserID = null, DeleteRequested = false, AdminComment = null (Decision D11).
Copy the comments exactly, including the curly apostrophe in row 1 and the "$1,600" in row 2 (the
transaction is $1,500; that's the seed data, don't change it). Don't apply dispute business rules
while seeding (don't change transaction amounts or descriptions).

### Counts panel on the Seed page

Under the buttons, show a small table with each table's current row count next to the expected
count from the top of this file (customers and employees counted separately by UserType). Pass the
counts from `SeedController.Index` in the ViewBag. This lets the team see at a glance whether seeding
worked.

### Then

Build, explain, and stop. The user runs the app, clicks the buttons in order, and reports the counts.

## Phase 3 - List views

Read-only controllers with an `Index` action only (no Create, Edit, Delete, or Details for this
milestone). Same constructor injection and async style as a scaffolded controller.

Name the bank-account controller `BankAccountsController`: the template already has an
`AccountController` for login, and `AccountsController` next to it is easy to confuse.

| Controller | Query | Columns (in this order) |
|---|---|---|
| CustomersController | `_context.Users.Where(u => u.UserType == UserType.Customer)` | Email, First Name, MI, Last Name, Street, City, State, Zip, Phone, Birthday, User Type, Active |
| EmployeesController | `_context.Users.Where(u => u.UserType != UserType.Customer)` | Email, First Name, MI, Last Name, User Type, Street, City, State, Zip, Phone, Active |
| BankAccountsController | `.Include(a => a.User).Include(a => a.ReviewedBy)` | Account Number, Owner (email), Account Name, Account Type, Balance, Approval Status, Reviewed By (full name), Active |
| TransactionsController | `.Include(t => t.Account).ThenInclude(a => a.User).Include(t => t.Disputes)` | Transaction #, Owner (email), Type, Description, Account Number, Amount, Date, Dispute Status, Comments, Approval Status, Active, Linked Transaction # |
| StockTypesController | `.Include(st => st.Stocks)` | Stock Type, Number of Stocks |
| StocksController | `.Include(s => s.StockType)` | Ticker, Name, Stock Type |
| StockHoldingsController | `.Include(h => h.Account).ThenInclude(a => a.User).Include(h => h.Stock).Include(h => h.PurchaseTransaction).ThenInclude(t => t.Account).Include(h => h.StockSales)` | Holding #, Owner (email), Stock Account, Ticker, Shares Purchased, Purchase Price, Purchase Date, Funding Account, Purchase Transaction #, Fee Transaction #, Shares Remaining |
| StockSalesController | `.Include(s => s.StockHolding).ThenInclude(h => h.Stock)` | Sale #, Holding #, Ticker, Shares Sold, Sale Price, Sale Date, Sale Transaction #, Fee Transaction # |
| DisputesController | `.Include(d => d.Transaction).Include(d => d.SubmittedBy).Include(d => d.ResolvedBy)` | Dispute #, Customer (email), Transaction #, Transaction Amount, Correct Amount, Customer Comment, Delete Requested, Status, Resolved By (email), Admin Comment |

Every list view:
- `<h2>` with the table name, then "Displaying N records" (use `Model.Count()`).
- Scaffolded table markup (`<table class="table">`, `DisplayNameFor` headers, `DisplayFor` cells).
- Money shows as currency, dates as MM/dd/yyyy, enums as their names, empty values as blank.
- Never show passwords or password hashes.
- StockSales shows "No stock sales have been recorded yet." when the list is empty, with the table
  headers still visible so graders can see the columns.
- Sort by the primary key ascending, except Customers and Employees (sort by last name, then first
  name) and Accounts (sort by account number).

Navbar: add a Bootstrap dropdown named "Seed Data" in `_Layout.cshtml` with links to all nine list
views and the Seed page.

Authorization: leave these pages open for this milestone so graders can check them, and put a
`// TODO: restrict to Employee/Admin in a later milestone` comment above each controller class.

## Phase 4 - Verify and package

1. `dotnet build` with no errors.
2. The Seed page counts panel matches every expected count.
3. Spot checks the user can do in the browser:
   - Customers: 51 rows; Michelle Banks has a blank MI; Christopher Baker's birthday is 02/07/1991.
   - Employees: 22 rows; 12 Admin and 10 Employee.
   - Accounts: 28 rows; 2290000005 is Reagan's Checking with $70,812.15; 2290000024 is CBaker's Stock,
     type Stock, Approved, reviewed by Jason White.
   - Transactions: 28 rows; #10 is a Withdraw of $578.12 dated 04/19/2026 with dispute status
     Submitted and comment "WebAI project snack expenses"; #4 is linked to #5.
   - Stock Holdings: 8 rows; holding 1 is 10 AAPL at $145.03, funded from 2290000021, 10 remaining.
   - Stock Sales: 0 rows, headers visible.
   - Disputes: 3 rows; dispute 2 is on transaction 7 with status Adjusted.
   - Stocks: 21 rows; StockTypes: 5 rows, with Ordinary showing 13 stocks.
4. Make a submission zip of the project folder without `bin/`, `obj/`, and `.vs/` folders, if the
   user asks for it.
5. Write a short summary the team can use to explain the work: the entities and relationships, why
   Balance is stored, how the transaction IDs are kept in line with the spreadsheet, and how
   SharesRemaining is calculated.

---

## Decisions (defaults to follow unless the team changes them in Phase 0)

| # | Conflict | Default | Why |
|---|---|---|---|
| D1 | Legacy documentation called workbook `Stock` accounts "Investment" | Use exact workbook `AccountType.Stock` | The workbook is the source of truth. |
| D2 | ERD feedback says calculate balance; seed has a Balance column | Store `Balance` on Account, seeded exactly | The seeded balances can't be rebuilt from the seeded transactions (2290000021 is seeded at $4,523.00, but its transactions net to $6,171.58), and 18 accounts have balances with no transactions. Later features must update Balance whenever they post a transaction. Worth confirming with a TA. |
| D3 | Seed has a `Reviewer` column; ERD doesn't | Add nullable `ReviewedByUserID` FK to AppUser | Otherwise a seeded column is missing (-1). "Jason White" is the only admin with that name. |
| D4 | `Approved` is blank for non-investment accounts | `ApprovalStatus` nullable; blank -> null | Only investment accounts need admin approval in the spec; null keeps the seed as written. |
| D5 | Legacy documentation called workbook `Withdraw` transactions "Withdrawal" | Use exact workbook `TransactionType.Withdraw` | The workbook is the source of truth. |
| D6 | Amount signs are inconsistent (withdrawals #6 and #10 are positive; others negative) | Seed every amount exactly as written | Graders compare to the seed. If the team wants one sign convention, ask a TA before changing #6 and #10. |
| D7 | Transactions #27 and #28 have no date | Store null | The workbook has blank dates, so no inferred date is added. |
| D8 | Seed has no approval status for transactions; #3 is a $6,000 deposit | All 28 seeded as Approved | They're historical records already reflected in the seeded balances. Flag #3 to a TA if unsure. |
| D9 | Seed has no LinkedTransactionID column | Link 4<->5, 8<->9, 11<->12 | Their descriptions say they're the two halves of each transfer; the ERD says only transfer halves fill this field. |
| D10 | Transactions.csv has a `DisputeStatus` column; the ERD stores status on Dispute | Don't store it on Transaction; show it on the Transactions list via `CurrentDisputeStatus` | Matches the ERD and still displays the column. |
| D11 | Seed doesn't say which admin resolved disputes 2 and 3, whether deletion was requested, or any admin comment | ResolvedByUserID null, DeleteRequested false, AdminComment null | Don't invent data. |
| D12 | Seed has a `Password` column | Stored as Identity's PasswordHash and never displayed | Spec: passwords are never shown. |
| D13 | The template seeds sample users and roles | Replace them | Only the seed data may be loaded at grading. |
| D14 | List views for this milestone | Open to any visitor, with a TODO to restrict later | Graders need to see them. |
