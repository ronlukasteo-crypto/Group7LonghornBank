//Name: Sadien Hirzallah
//Date: 12/03/2026
//Description: Customer bank accounts: apply for an account, My Accounts, rename, and admin activate/deactivate (Longhorn Bank, Team 7)

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;
using Group7LonghornBank.Services;

namespace Group7LonghornBank.Controllers
{
    public class BankAccountsController : Controller
    {
        private readonly AppDbContext _context;

        //--SADIEN--
        //S4: UserManager finds the logged-in customer; the email service (Heidi, H0) sends the D15 email
        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailService _emailService;

        public BankAccountsController(AppDbContext context, UserManager<AppUser> userManager, IEmailService emailService)
        {
            _context = context;
            _userManager = userManager;
            _emailService = emailService;
        }

        //--SADIEN--
        // GET: BankAccounts/Index
        //S5: the customer home page ("My Accounts"). message is an optional route value shown after a change
        //(for example after renaming an account). Replaces the Phase 1 seed list.
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Index(String message)
        {
            //Spec: a customer must apply for an account before doing anything else
            if (await HasAnyAccountAsync(User.Identity.Name) == false)
            {
                return RedirectToAction("Apply");
            }

            AppUser user = await _userManager.FindByNameAsync(User.Identity.Name);

            //D11: every account is listed, inactive ones included (they are labeled, not hidden)
            List<Account> accounts = await _context.Accounts
                                        .Where(a => a.UserID == user.Id)
                                        .OrderBy(a => a.AccountNumber)
                                        .ToListAsync();

            //D12: a disabled profile is view-only, so the view hides every link that changes something
            ViewBag.ProfileDisabled = (user.IsActive == false);

            //D10: "Open an Investment Account" only if they don't already have one (a rejected application doesn't count)
            ViewBag.HasInvestment = accounts.Any(a => a.AccountType == AccountType.Stock && a.ApprovalStatus != ApprovalStatus.Rejected);

            ViewBag.Message = message;
            return View(accounts);
        }

        //--SADIEN--
        // GET: BankAccounts/Rename/5
        //S6: rename one of my own active accounts
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Rename(int? id)
        {
            if (id == null)
            {
                return View("Error", new String[] { "Please choose an account to rename." });
            }

            //ownership check: the account must exist AND belong to the logged-in customer
            Account account = await _context.Accounts
                                    .FirstOrDefaultAsync(a => a.AccountID == id && a.User.UserName == User.Identity.Name);

            String strError = await CheckCanRenameAsync(account);
            if (strError != "")
            {
                return View("Error", new String[] { strError });
            }

            //map the domain model to the view model
            RenameAccountViewModel ravm = new RenameAccountViewModel();
            ravm.AccountID = account.AccountID;
            ravm.AccountName = account.AccountName;

            ViewBag.MaskedNumber = account.MaskedNumber;
            return View(ravm);
        }

        //--SADIEN--
        // POST: BankAccounts/Rename
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Rename(RenameAccountViewModel ravm)
        {
            //the AccountID came from a hidden field, so check ownership and the rules again
            Account account = await _context.Accounts
                                    .FirstOrDefaultAsync(a => a.AccountID == ravm.AccountID && a.User.UserName == User.Identity.Name);

            String strError = await CheckCanRenameAsync(account);
            if (strError != "")
            {
                return View("Error", new String[] { strError });
            }

            //missing or too-long name: show the form again with the messages
            if (ModelState.IsValid == false)
            {
                ViewBag.MaskedNumber = account.MaskedNumber;
                return View(ravm);
            }

            //only the name changes; the account number is never touched
            account.AccountName = ravm.AccountName.Trim();
            await _context.SaveChangesAsync();

            return RedirectToAction("Index", new { message = "Your account " + account.MaskedNumber + " is now named \"" + account.AccountName + "\"." });
        }

        //--SADIEN--
        //S6: returns "" if this account may be renamed by the logged-in customer, otherwise the reason it can't
        private async Task<String> CheckCanRenameAsync(Account account)
        {
            //not found, or someone else's account (we don't say which, so account IDs can't be probed)
            if (account == null)
            {
                return "That account was not found or does not belong to you.";
            }

            //D12: a disabled profile is view-only
            AppUser user = await _userManager.FindByNameAsync(User.Identity.Name);
            if (user.IsActive == false)
            {
                return "Your profile is disabled, so you can't rename accounts. Please contact the bank.";
            }

            //D11: an inactive account can't be renamed
            if (account.IsActive == false)
            {
                return "This account is inactive, so it can't be renamed.";
            }

            //--SADIEN-- (S8 fix) D10: a rejected investment application isn't a usable account, so it can't be renamed
            if (account.ApprovalStatus == ApprovalStatus.Rejected)
            {
                return "This investment application was rejected, so it can't be renamed.";
            }

            return "";
        }

        //--SADIEN--
        // GET: BankAccounts/Manage
        //S7: admin list of every account, with an optional search by account number or customer last name.
        //message is the confirmation shown after Activate/Deactivate.
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Manage(String search, String message)
        {
            //Search slides: start with every record, then narrow it down
            var query = from a in _context.Accounts select a;

            if (String.IsNullOrWhiteSpace(search) == false)
            {
                String strSearch = search.Trim();
                query = query.Where(a => a.AccountNumber.ToString().Contains(strSearch) || a.User.LastName.Contains(strSearch));
            }

            //Include the owner so the view can show the customer's name
            List<Account> accounts = await query.Include(a => a.User)
                                                .OrderBy(a => a.AccountNumber)
                                                .ToListAsync();

            //HW4 record count: "Displaying X of Y accounts"
            ViewBag.AllAccounts = await _context.Accounts.CountAsync();
            ViewBag.SelectedAccounts = accounts.Count;
            ViewBag.Search = search;
            ViewBag.Message = message;

            return View(accounts);
        }

        //--SADIEN--
        // POST: BankAccounts/ToggleActive/5
        //S7 + D11: an admin deactivates or reactivates any account. Nothing is deleted: the balance and
        //every transaction stay exactly as they were (D16).
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ToggleActive(int? id, String search)
        {
            if (id == null)
            {
                return View("Error", new String[] { "Please choose an account." });
            }

            Account account = await _context.Accounts.FirstOrDefaultAsync(a => a.AccountID == id);
            if (account == null)
            {
                return View("Error", new String[] { "That account was not found." });
            }

            //flip the status; only IsActive changes
            account.IsActive = !account.IsActive;
            await _context.SaveChangesAsync();

            String strMessage = "Account " + account.AccountNumber + " (" + account.AccountName + ") has been ";
            if (account.IsActive)
            {
                strMessage = strMessage + "activated.";
            }
            else
            {
                strMessage = strMessage + "deactivated.";
            }

            //back to the list, keeping the admin's search
            return RedirectToAction("Manage", new { search = search, message = strMessage });
        }

        //--SADIEN--
        //Spec: true if the customer has an account in any status (used for the "must apply first" gate)
        private async Task<Boolean> HasAnyAccountAsync(String strUserName)
        {
            return await _context.Accounts.AnyAsync(a => a.User.UserName == strUserName);
        }

        //--SADIEN--
        // GET: BankAccounts/Apply
        //S4: type is an optional route value that preselects the account type ("Open an Investment Account" on S5)
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Apply(String type)
        {
            ApplyViewModel avm = new ApplyViewModel();

            //--SADIEN-- (S8 fix) D12: tell a disabled customer up front instead of only after they submit
            AppUser user = await _userManager.FindByNameAsync(User.Identity.Name);
            if (user.IsActive == false)
            {
                ViewBag.ErrorMessage = "Your profile is disabled, so you can't apply for new accounts. Please contact the bank.";
            }

            //turn the route value into an account type (the investment type is called Stock in the code)
            if (type != null)
            {
                switch (type.ToLower())
                {
                    case "checking":
                        avm.SelectedType = AccountType.Checking;
                        break;
                    case "savings":
                        avm.SelectedType = AccountType.Savings;
                        break;
                    case "ira":
                        avm.SelectedType = AccountType.IRA;
                        break;
                    case "investment":
                    case "stock":
                        avm.SelectedType = AccountType.Stock;
                        break;
                }
            }

            return View(avm);
        }

        //--SADIEN--
        // POST: BankAccounts/Apply
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Apply(ApplyViewModel avm)
        {
            //data annotation problems (no type chosen, negative deposit)
            if (ModelState.IsValid == false)
            {
                return View(avm);
            }

            AppUser user = await _userManager.FindByNameAsync(User.Identity.Name);

            //D12: a disabled profile is view-only, so it can't apply for new accounts
            if (user.IsActive == false)
            {
                ViewBag.ErrorMessage = "Your profile is disabled, so you can't apply for new accounts. Please contact the bank.";
                return View(avm);
            }

            //every rule below is checked before anything is added (CLAUDE.md 4.13)
            String strError = await CheckApplicationAsync(avm, user);
            if (strError != "")
            {
                ViewBag.ErrorMessage = strError;
                return View(avm);
            }

            //D5: the initial deposit counts toward the $5,000 IRA limit. A new IRA has no contributions yet,
            //so the room left is the whole limit. Over it -> show the three choices; nothing is saved yet.
            if (avm.SelectedType == AccountType.IRA && avm.InitialDeposit > Account.IRA_CONTRIBUTION_LIMIT)
            {
                return View("IraOverLimit", avm);
            }

            return await CreateAccountAsync(avm, user);
        }

        //--SADIEN--
        // POST: BankAccounts/ConfirmIraOption
        // Prefill the application after an over-limit request. The normal Apply action handles submission.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> ConfirmIraOption(ApplyViewModel avm, string? iraLimitChoice = null)
        {
            //this page only handles IRAs; anything else goes back to the normal form
            if (ModelState.IsValid == false || avm.SelectedType != AccountType.IRA)
            {
                return RedirectToAction("Apply");
            }

            AppUser user = await _userManager.FindByNameAsync(User.Identity.Name);

            //D12: a disabled profile can't apply
            if (user.IsActive == false)
            {
                ViewBag.ErrorMessage = "Your profile is disabled, so you can't apply for new accounts. Please contact the bank.";
                return View("Apply", avm);
            }

            if (iraLimitChoice == "edit")
            {
                return View("Apply", avm);
            }

            // A new IRA has the full contribution limit available.
            avm.InitialDeposit = Math.Min(avm.InitialDeposit ?? Account.IRA_CONTRIBUTION_LIMIT, Account.IRA_CONTRIBUTION_LIMIT);
            ModelState.Remove(nameof(ApplyViewModel.InitialDeposit));

            String strError = await CheckApplicationAsync(avm, user);
            if (strError != "")
            {
                ViewBag.ErrorMessage = strError;
                return View("Apply", avm);
            }

            ViewBag.AdjustmentMessage = $"Review the initial deposit of {avm.InitialDeposit:C}, then submit the application when ready.";
            return View("Apply", avm);
        }

        //--SADIEN--
        //S4: every application rule except the IRA $5,000 limit (D4, D10, D26). Returns "" when everything passes,
        //otherwise the message to show. Apply and ConfirmIraOption both call this, so the rules live in one place.
        private async Task<String> CheckApplicationAsync(ApplyViewModel avm, AppUser user)
        {
            AccountType accountType = avm.SelectedType.Value;

            //D10: one IRA per customer (any status)
            if (accountType == AccountType.IRA)
            {
                Boolean bolHasIra = await _context.Accounts.AnyAsync(a => a.UserID == user.Id && a.AccountType == AccountType.IRA);
                if (bolHasIra)
                {
                    return "You already have an IRA. Each customer may have only one IRA.";
                }
            }

            //D10: one investment account per customer; a rejected application doesn't count
            if (accountType == AccountType.Stock)
            {
                Boolean bolHasInvestment = await _context.Accounts.AnyAsync(a => a.UserID == user.Id
                                                                              && a.AccountType == AccountType.Stock
                                                                              && a.ApprovalStatus != ApprovalStatus.Rejected);
                if (bolHasInvestment)
                {
                    return "You already have an investment account (or an application waiting for approval). Each customer may have only one.";
                }
            }

            //D26: checking, savings, and IRA need an initial deposit greater than $0; investment may be blank or $0
            if (accountType != AccountType.Stock)
            {
                if (avm.InitialDeposit == null || avm.InitialDeposit <= 0)
                {
                    return "Please enter an initial deposit greater than $0.00.";
                }
            }

            //money has cents only; a third decimal place would be rounded away silently
            if (avm.InitialDeposit != null && Math.Round(avm.InitialDeposit.Value, 2) != avm.InitialDeposit.Value)
            {
                return "Please enter an amount with at most two decimal places.";
            }

            //D4: only customers age 70 or younger can contribute to an IRA, and an IRA needs an initial deposit
            if (accountType == AccountType.IRA && user.CanContributeToIra == false)
            {
                return "Customers older than " + AppUser.IRA_MAX_CONTRIBUTION_AGE + " can't contribute to an IRA, so you can't open one with an initial deposit.";
            }

            return "";
        }

        //--SADIEN--
        //S4: builds the account (and its initial deposit), saves both with ONE SaveChangesAsync (CLAUDE.md 4.13),
        //emails the customer (D15), and shows the confirmation. Only call this after every rule has passed.
        private async Task<IActionResult> CreateAccountAsync(ApplyViewModel avm, AppUser user)
        {
            AccountType accountType = avm.SelectedType.Value;

            //a blank initial deposit (allowed only for investment accounts, D26) means $0
            Decimal decDeposit = 0m;
            if (avm.InitialDeposit != null)
            {
                decDeposit = avm.InitialDeposit.Value;
            }

            //the new account: next number, default name (D25), balance starts at $0 and grows only through
            //an approved deposit below (D1)
            Account account = new Account();
            account.AccountNumber = await GetNextAccountNumberAsync();
            account.AccountType = accountType;
            account.AccountName = account.DefaultName;
            account.Balance = 0m;
            account.IsActive = true;
            account.User = user;

            //D10: investment accounts wait for admin approval; the other types need no approval (null, like the seed)
            if (accountType == AccountType.Stock)
            {
                account.ApprovalStatus = ApprovalStatus.Pending;
            }
            else
            {
                account.ApprovalStatus = null;
            }

            _context.Accounts.Add(account);

            //the initial deposit is a normal Deposit transaction "from an outside source" (D26)
            Boolean bolDepositPending = false;
            if (decDeposit > 0)
            {
                Transaction deposit = new Transaction();
                deposit.Account = account;
                deposit.Amount = decDeposit;
                deposit.TransactionDate = DateTime.Today;
                deposit.TransactionType = TransactionType.Deposit;
                deposit.Description = "Initial deposit";
                deposit.IsActive = true;

                //D1: $5,000 or more waits for an admin; the balance changes only when it is approved
                if (decDeposit >= Account.LARGE_DEPOSIT_LIMIT)
                {
                    deposit.ApprovalStatus = ApprovalStatus.Pending;
                    bolDepositPending = true;
                }
                else
                {
                    deposit.ApprovalStatus = ApprovalStatus.Approved;
                    account.Balance = account.Balance + decDeposit;
                }

                _context.Transactions.Add(deposit);
            }

            //one save for the account and its deposit: both are saved or neither is
            await _context.SaveChangesAsync();

            //the confirmation lines (shown on the Success page and repeated in the email)
            List<String> messages = new List<String>();
            String strTypeName = accountType.ToString();
            if (accountType == AccountType.Stock)
            {
                strTypeName = "Investment";
            }
            messages.Add("Your new " + strTypeName + " account \"" + account.AccountName + "\" (" + account.MaskedNumber + ") has been created.");

            if (decDeposit > 0 && bolDepositPending)
            {
                messages.Add("Your initial deposit of " + decDeposit.ToString("C") + " is pending admin approval. It will be added to your balance once it is approved.");
            }
            else if (decDeposit > 0)
            {
                messages.Add("Your initial deposit of " + decDeposit.ToString("C") + " has been added. Your balance is " + account.Balance.ToString("C") + ".");
            }

            if (accountType == AccountType.Stock)
            {
                messages.Add("Your investment account is awaiting admin approval before you can buy stock.");
            }

            //D15: email for every successful application (the service adds "Team 7: " and never throws)
            String strBody = "Hello " + user.FirstName + ",\n\n" + String.Join("\n", messages) + "\n\nThank you for banking with Longhorn Bank & Trust.";
            await _emailService.SendEmailAsync(user.Email, "Your new Longhorn account", strBody);

            return View("Success", messages.ToArray());
        }

        //--SADIEN--
        //Spec: account numbers start at 2290000001; each new one is the highest existing number + 1
        private async Task<Int64> GetNextAccountNumberAsync()
        {
            //Max() fails on an empty table, so check first
            if (await _context.Accounts.AnyAsync() == false)
            {
                return Account.FIRST_ACCOUNT_NUMBER;
            }

            Int64 lngHighest = await _context.Accounts.MaxAsync(a => a.AccountNumber);
            return lngHighest + 1;
        }
    }
}
