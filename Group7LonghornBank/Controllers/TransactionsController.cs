//Name: Lukas Ronningen
//Date: 12/02/2026
//Description: Deposits, withdrawals, transfers, and transaction history (Longhorn Bank, Team 7)

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;
using Group7LonghornBank.Services;

namespace Group7LonghornBank.Controllers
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

        // Read-only list of every seeded transaction (Phase 1 page, reached from the admin Seed Data menu)
        [Authorize(Roles = "Employee,Admin")]
        public async Task<IActionResult> Index()
        {
            List<Transaction> items = await _context.Transactions.Include(t => t.Account).ThenInclude(a => a.User).Include(t => t.Disputes)
                .OrderBy(t => t.TransactionID)
                .ToListAsync();
            return View(items);
        }

        //--LUKAS--
        // GET: Transactions/AccountDetail/5
        // Account header plus every active transaction, newest first (spec: account detail page)
        public async Task<IActionResult> AccountDetail(int? id)
        {
            //no id in the URL
            if (id == null)
            {
                return View("Error", new String[] { "Please specify an account to view." });
            }

            //load the account with its owner and its transactions (needed for pending deposits and counts)
            Account? account = await _context.Accounts
                                    .Include(a => a.User)
                                    .Include(a => a.Transactions)
                                    .FirstOrDefaultAsync(a => a.AccountID == id);

            //id doesn't match a record
            if (account == null)
            {
                return View("Error", new String[] { "This account does not exist in the database." });
            }

            //customers may only see their own accounts; employees and admins may see any (employee transaction search)
            if (User.IsInRole("Customer") && account.User.UserName != User.Identity!.Name)
            {
                return View("Error", new String[] { "You are not authorized to view this account." });
            }

            //spec: a customer with no banking product must apply for one first
            if (User.IsInRole("Customer") && await HasAnyAccountAsync(User.Identity!.Name!) == false)
            {
                return RedirectToAction("Apply", "BankAccounts");
            }

            //D23: inactive (removed) transactions never appear; default sort is date, newest first
            List<Transaction> activeTransactions = account.Transactions
                                                    .Where(t => t.IsActive == true)
                                                    .OrderByDescending(t => t.TransactionDate)
                                                    .ThenByDescending(t => t.TransactionID)
                                                    .ToList();

            AccountDetailViewModel advm = BuildAccountDetailViewModel(account, activeTransactions);

            //"Displaying X of Y Transactions": nothing is filtered yet, so X equals Y
            ViewBag.AllTransactions = account.Transactions.Count(t => t.IsActive == true);
            ViewBag.SelectedTransactions = activeTransactions.Count;

            return View(advm);
        }

        //--LUKAS--
        // GET: Transactions/Details/5
        // One transaction with its account(s) and any disputes (spec: transaction detail page)
        public async Task<IActionResult> Details(int? id)
        {
            //no id in the URL
            if (id == null)
            {
                return View("Error", new String[] { "Please specify a transaction to view." });
            }

            //load the transaction, its account and owner, the other half of a transfer, and the disputes with their resolving admin
            Transaction? transaction = await _context.Transactions
                                            .Include(t => t.Account).ThenInclude(a => a.User)
                                            .Include(t => t.LinkedTransaction).ThenInclude(l => l!.Account)
                                            .Include(t => t.Disputes).ThenInclude(d => d.ResolvedBy)
                                            .FirstOrDefaultAsync(t => t.TransactionID == id);

            //id doesn't match a record
            if (transaction == null)
            {
                return View("Error", new String[] { "This transaction does not exist in the database." });
            }

            //customers may only see their own transactions; employees and admins may see any
            if (User.IsInRole("Customer") && transaction.Account.User.UserName != User.Identity!.Name)
            {
                return View("Error", new String[] { "You are not authorized to view this transaction." });
            }

            //customers see XXXXXX0003, employees and admins the full number (D17)
            ViewBag.ShowFullAccountNumber = (User.IsInRole("Customer") == false);

            //newest dispute first
            ViewBag.Disputes = transaction.Disputes.OrderByDescending(d => d.DisputeID).ToList();

            //D14: the Dispute button shows only to the owning customer, with an active profile, on an active
            //Approved transaction, with no dispute waiting (Submitted) and none ever Accepted
            Boolean bolShowDisputeButton = false;
            if (User.IsInRole("Customer")
                && transaction.Account.User.IsActive == true
                && transaction.IsActive == true
                && transaction.ApprovalStatus == ApprovalStatus.Approved)
            {
                //DisputeStatus.Accepted (= 1) is added to the enum in H5, so compare the number until then
                Boolean bolWaiting = transaction.Disputes.Any(d => d.DisputeStatus == DisputeStatus.Submitted);
                Boolean bolAccepted = transaction.Disputes.Any(d => (Int32)d.DisputeStatus == 1);
                bolShowDisputeButton = (bolWaiting == false && bolAccepted == false);
            }
            ViewBag.ShowDisputeButton = bolShowDisputeButton;

            return View(transaction);
        }

        //--LUKAS--
        // GET: Transactions/Deposit
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Deposit(int? accountId)
        {
            //D12: a disabled profile is view-only
            AppUser? user = await _userManager.FindByNameAsync(User.Identity!.Name!);
            if (user == null || user.IsActive == false)
            {
                return View("Error", new String[] { "Your profile is currently disabled, so you cannot make deposits. Please contact the bank." });
            }

            //spec: a customer with no banking product must apply for one first
            if (await HasAnyAccountAsync(User.Identity!.Name!) == false)
            {
                return RedirectToAction("Apply", "BankAccounts");
            }

            DepositViewModel dvm = new DepositViewModel();

            //Spec: the date defaults to today
            dvm.TransactionDate = DateTime.Today;

            //preselect the account if the customer came from a link on an account page
            if (accountId != null)
            {
                dvm.AccountID = accountId.Value;
            }

            ViewBag.AllAccounts = await GetCustomerAccountsSelectList(User.Identity!.Name!);
            return View(dvm);
        }

        //--LUKAS--
        // POST: Transactions/Deposit
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Deposit(DepositViewModel dvm)
        {
            //data annotation problems (missing amount, bad date, etc.)
            if (ModelState.IsValid == false)
            {
                ViewBag.AllAccounts = await GetCustomerAccountsSelectList(User.Identity!.Name!);
                return View(dvm);
            }

            Decimal decAmount = dvm.Amount!.Value;

            //D12: a disabled profile is view-only
            AppUser? user = await _userManager.FindByNameAsync(User.Identity!.Name!);
            if (user == null || user.IsActive == false)
            {
                return View("Error", new String[] { "Your profile is currently disabled, so you cannot make deposits. Please contact the bank." });
            }

            //the account must exist and belong to this customer (the posted ID could have been changed)
            Account? account = await _context.Accounts
                                    .Include(a => a.Transactions)
                                    .FirstOrDefaultAsync(a => a.AccountID == dvm.AccountID && a.User.UserName == User.Identity!.Name);
            if (account == null)
            {
                return View("Error", new String[] { "That account was not found or does not belong to you." });
            }

            //D10 + D11: inactive accounts, and investment accounts not yet approved, can't receive deposits
            if (account.CanUse == false)
            {
                ViewBag.ErrorMessage = "This account is not available for deposits (it is inactive or still awaiting approval).";
                ViewBag.AllAccounts = await GetCustomerAccountsSelectList(User.Identity!.Name!);
                return View(dvm);
            }

            //Spec: deposits cannot be negative or zero
            if (decAmount <= 0)
            {
                ViewBag.ErrorMessage = "Deposits must be greater than $0.00.";
                ViewBag.AllAccounts = await GetCustomerAccountsSelectList(User.Identity!.Name!);
                return View(dvm);
            }

            //money has cents only; a third decimal place would be rounded away silently
            if (Math.Round(decAmount, 2) != decAmount)
            {
                ViewBag.ErrorMessage = "Please enter an amount with at most two decimal places.";
                ViewBag.AllAccounts = await GetCustomerAccountsSelectList(User.Identity!.Name!);
                return View(dvm);
            }

            //IRA rules (D4, D5, OD2)
            if (account.AccountType == AccountType.IRA)
            {
                //D4: only customers age 70 or younger can contribute
                if (user.CanContributeToIra == false)
                {
                    ViewBag.ErrorMessage = "Customers older than " + AppUser.IRA_MAX_CONTRIBUTION_AGE + " cannot contribute to an IRA.";
                    ViewBag.AllAccounts = await GetCustomerAccountsSelectList(User.Identity!.Name!);
                    return View(dvm);
                }

                //OD2: an IRA contribution must be dated today or later
                if (dvm.TransactionDate.Date < DateTime.Today)
                {
                    ViewBag.ErrorMessage = "IRA contributions must be dated today or later.";
                    ViewBag.AllAccounts = await GetCustomerAccountsSelectList(User.Identity!.Name!);
                    return View(dvm);
                }

                //D5: the $5,000 limit counts Approved and Pending contributions
                if (decAmount > account.RemainingIraContribution)
                {
                    //show the three choices: use the remaining amount, edit the amount, or cancel (nothing is saved yet)
                    ViewBag.Remaining = account.RemainingIraContribution;
                    ViewBag.AccountName = account.AccountName;
                    return View("IraOverLimit", dvm);
                }
            }

            //every rule passed, so build the transaction (nothing is saved until the single SaveChangesAsync below)
            Transaction deposit = new Transaction();
            deposit.Account = account;
            deposit.Amount = decAmount;
            deposit.TransactionDate = dvm.TransactionDate;
            deposit.TransactionType = TransactionType.Deposit;
            deposit.Description = dvm.Description;
            deposit.Comments = dvm.Comments;
            deposit.IsActive = true;

            String strMessage;

            //Spec + D1: deposits of $5,000 or more wait for admin approval and don't change the balance yet
            if (decAmount >= Account.LARGE_DEPOSIT_LIMIT)
            {
                deposit.ApprovalStatus = ApprovalStatus.Pending;
                strMessage = "Your deposit is pending admin approval and is not yet included in your available balance.";
            }
            else
            {
                deposit.ApprovalStatus = ApprovalStatus.Approved;
                account.Balance += decAmount;
                strMessage = "Your deposit of " + decAmount.ToString("C") + " was added to " + account.MaskedNumber + ".";
            }

            _context.Transactions.Add(deposit);
            await _context.SaveChangesAsync();

            return View("Success", new String[] { strMessage, "Available balance: " + account.Balance.ToString("C") });
        }

        //--LUKAS--
        // GET: Transactions/Withdraw
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Withdraw(int? accountId)
        {
            //D12: a disabled profile is view-only
            AppUser? user = await _userManager.FindByNameAsync(User.Identity!.Name!);
            if (user == null || user.IsActive == false)
            {
                return View("Error", new String[] { "Your profile is currently disabled, so you cannot make withdrawals. Please contact the bank." });
            }

            //spec: a customer with no banking product must apply for one first
            if (await HasAnyAccountAsync(User.Identity!.Name!) == false)
            {
                return RedirectToAction("Apply", "BankAccounts");
            }

            WithdrawViewModel wvm = new WithdrawViewModel();

            //Spec: the date defaults to today
            wvm.TransactionDate = DateTime.Today;

            //preselect the account if the customer came from a link on an account page
            if (accountId != null)
            {
                wvm.AccountID = accountId.Value;
            }

            ViewBag.AllAccounts = await GetCustomerAccountsSelectList(User.Identity!.Name!);
            return View(wvm);
        }

        //--LUKAS--
        // POST: Transactions/Withdraw
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Withdraw(WithdrawViewModel wvm)
        {
            //data annotation problems (missing amount, bad date, etc.)
            if (ModelState.IsValid == false)
            {
                ViewBag.AllAccounts = await GetCustomerAccountsSelectList(User.Identity!.Name!);
                return View(wvm);
            }

            Decimal decAmount = wvm.Amount!.Value;

            //D12: a disabled profile is view-only
            AppUser? user = await _userManager.FindByNameAsync(User.Identity!.Name!);
            if (user == null || user.IsActive == false)
            {
                return View("Error", new String[] { "Your profile is currently disabled, so you cannot make withdrawals. Please contact the bank." });
            }

            //the account must exist and belong to this customer (the posted ID could have been changed)
            Account? account = await _context.Accounts
                                    .FirstOrDefaultAsync(a => a.AccountID == wvm.AccountID && a.User.UserName == User.Identity!.Name);
            if (account == null)
            {
                return View("Error", new String[] { "That account was not found or does not belong to you." });
            }

            //D10 + D11: inactive accounts, and investment accounts not yet approved, can't be used
            if (account.CanUse == false)
            {
                return await WithdrawFormWithErrorAsync(wvm, "This account is not available for withdrawals (it is inactive or still awaiting approval).");
            }

            //Spec: withdrawals cannot be negative or zero
            if (decAmount <= 0)
            {
                return await WithdrawFormWithErrorAsync(wvm, "Withdrawals must be greater than $0.00.");
            }

            //money has cents only; a third decimal place would be rounded away silently
            if (Math.Round(decAmount, 2) != decAmount)
            {
                return await WithdrawFormWithErrorAsync(wvm, "Please enter an amount with at most two decimal places.");
            }

            //what leaves the customer's hands, the fee (if any), and the total taken from the account
            Decimal decWithdrawn = decAmount;
            Decimal decFee = 0m;
            Decimal decTotalOut = decAmount;

            //D6: IRA distributions. Age 65 or older is qualified: no fee and no cap, like a normal withdrawal.
            if (account.AccountType == AccountType.IRA && user.IsQualifiedForIraDistribution == false)
            {
                //unqualified: $3,000 maximum
                if (decAmount > Account.IRA_UNQUALIFIED_MAX)
                {
                    return await WithdrawFormWithErrorAsync(wvm, "Unqualified IRA distributions are limited to " + Account.IRA_UNQUALIFIED_MAX.ToString("C") + ".");
                }

                //the customer must actively choose how the $30 fee is handled (no default)
                if (wvm.FeeOption == null)
                {
                    return await WithdrawFormWithErrorAsync(wvm, "An unqualified IRA distribution has a " + Account.IRA_UNQUALIFIED_FEE.ToString("C") + " fee. Please choose how to pay it.");
                }

                decFee = Account.IRA_UNQUALIFIED_FEE;

                if (wvm.FeeOption == FeeOption.AddFeeOnTop)
                {
                    //customer receives the amount; the account loses amount + fee
                    decWithdrawn = decAmount;
                    decTotalOut = decAmount + decFee;
                }
                else
                {
                    //fee comes out of the amount; the customer receives amount - fee and the account loses the amount
                    if (decAmount <= decFee)
                    {
                        return await WithdrawFormWithErrorAsync(wvm, "The amount must be more than the " + decFee.ToString("C") + " fee.");
                    }
                    decWithdrawn = decAmount - decFee;
                    decTotalOut = decAmount;
                }
            }

            //D2: overdraft = rejection (including the fee). Email the customer, save nothing.
            if (account.WouldOverdraw(decTotalOut))
            {
                await SendInsufficientFundsEmailAsync(user, account, decTotalOut, "You tried to withdraw " + decAmount.ToString("C") + ".");
                return await WithdrawFormWithErrorAsync(wvm, "Insufficient funds: this withdrawal would take the account below $0.00. Nothing was changed, and we emailed you the details.");
            }

            //every rule passed, so build the transactions (nothing is saved until the single SaveChangesAsync below).
            //Money out is stored as a negative amount, like the seeded stock purchases.
            Transaction withdrawal = new Transaction();
            withdrawal.Account = account;
            withdrawal.Amount = -decWithdrawn;
            withdrawal.TransactionDate = wvm.TransactionDate;
            withdrawal.TransactionType = TransactionType.Withdraw;
            withdrawal.Description = wvm.Description;
            withdrawal.Comments = wvm.Comments;
            withdrawal.ApprovalStatus = ApprovalStatus.Approved;
            withdrawal.IsActive = true;
            _context.Transactions.Add(withdrawal);

            //D6: the unqualified fee is its own Fee transaction
            if (decFee > 0)
            {
                Transaction fee = new Transaction();
                fee.Account = account;
                fee.Amount = -decFee;
                fee.TransactionDate = wvm.TransactionDate;
                fee.TransactionType = TransactionType.Fee;
                fee.Description = Account.IRA_FEE_DESCRIPTION;
                fee.ApprovalStatus = ApprovalStatus.Approved;
                fee.IsActive = true;
                _context.Transactions.Add(fee);
            }

            account.Balance -= decTotalOut;
            await _context.SaveChangesAsync();

            //confirmation with the breakdown
            List<String> messages = new List<String>();
            messages.Add("Amount received: " + decWithdrawn.ToString("C") + " from " + account.MaskedNumber + ".");
            if (decFee > 0)
            {
                messages.Add("Fee: " + decFee.ToString("C") + " (" + Account.IRA_FEE_DESCRIPTION + ").");
            }
            messages.Add("Total charged to the account: " + decTotalOut.ToString("C") + ".");
            messages.Add("New available balance: " + account.Balance.ToString("C"));
            return View("Success", messages.ToArray());
        }

        //--LUKAS--
        //shows the withdraw form again with a business-rule message; the dropdown must be rebuilt every time
        private async Task<IActionResult> WithdrawFormWithErrorAsync(WithdrawViewModel wvm, String strErrorMessage)
        {
            ViewBag.ErrorMessage = strErrorMessage;
            ViewBag.AllAccounts = await GetCustomerAccountsSelectList(User.Identity!.Name!);
            return View("Withdraw", wvm);
        }

        //--LUKAS--
        //builds the account dropdown: the customer's usable accounts as name | masked number | balance (spec: Transfers)
        private async Task<SelectList> GetCustomerAccountsSelectList(String strUserName)
        {
            //D11: only active accounts can move money
            List<Account> accountList = await _context.Accounts
                                            .Where(a => a.User.UserName == strUserName && a.IsActive == true)
                                            .OrderBy(a => a.AccountNumber)
                                            .ToListAsync();

            //D10: investment accounts only after approval (CanUse covers both rules)
            accountList = accountList.Where(a => a.CanUse).ToList();

            //AccountID is the value; DropdownText is a calculated property on Account
            return new SelectList(accountList, "AccountID", "DropdownText");
        }

        //--LUKAS--
        //packages the account, the transactions to list, and the pending deposits for the AccountDetail view
        private AccountDetailViewModel BuildAccountDetailViewModel(Account account, List<Transaction> shownTransactions)
        {
            AccountDetailViewModel advm = new AccountDetailViewModel();
            advm.Account = account;
            advm.Transactions = shownTransactions;

            //D1: large deposits waiting for admin approval; they don't change Balance yet
            advm.PendingDeposits = account.Transactions
                                    .Where(t => t.IsActive == true
                                             && t.TransactionType == TransactionType.Deposit
                                             && t.ApprovalStatus == ApprovalStatus.Pending)
                                    .OrderByDescending(t => t.TransactionDate)
                                    .ToList();

            //customers see the masked number, employees and admins the full number (D17)
            advm.ShowFullAccountNumber = (User.IsInRole("Customer") == false);

            //D11 + D12: only the owner, on an active account, with an active profile, may start a transaction
            Boolean bolOwnerActive = false;
            if (User.IsInRole("Customer") && account.User.IsActive == true)
            {
                bolOwnerActive = true;
            }
            advm.ShowActionButtons = bolOwnerActive && account.CanUse;

            return advm;
        }

        //--LUKAS--
        //spec: a customer with no account in any status must apply before using the site (one-line query)
        private async Task<Boolean> HasAnyAccountAsync(String strUserName)
        {
            return await _context.Accounts.AnyAsync(a => a.User.UserName == strUserName);
        }

        //--LUKAS--
        //D2 + D15: emails the customer that a transaction was rejected for insufficient funds.
        //Nothing was saved or charged. Called by deposits, withdrawals, transfers, and stock trades.
        private async Task SendInsufficientFundsEmailAsync(AppUser user, Account account, Decimal decAttempted, String strWhatHappened)
        {
            String strSubject = "Insufficient funds";

            String strBody = "Hello " + user.FirstName + "," + Environment.NewLine + Environment.NewLine
                           + strWhatHappened + Environment.NewLine
                           + "Account: " + account.AccountName + " (" + account.MaskedNumber + ")" + Environment.NewLine
                           + "Amount attempted: " + decAttempted.ToString("C") + Environment.NewLine
                           + "Available balance: " + account.Balance.ToString("C") + Environment.NewLine + Environment.NewLine
                           + "Because the account does not have enough money, the transaction was not completed. "
                           + "No money was moved and no fees were charged.";

            //the email service adds "Team 7: " to the subject and never throws
            await _emailService.SendEmailAsync(user.Email!, strSubject, strBody);
        }
    }
}
