//Name: Lukas Ronningen
//Date: 12/02/2026
//Description: Deposits, withdrawals, transfers, and transaction history (Longhorn Bank, Team 7)

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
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
