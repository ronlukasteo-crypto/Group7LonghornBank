using System.Data;
using System.Linq;
using System.Threading.Tasks;
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;
using Group7LonghornBank.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Group7LonghornBank.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;

        public AdminController(AppDbContext context, IEmailService emailService)
        {
            _context = context;
            _emailService = emailService;
        }

        public async Task<IActionResult> Index()
        {
            ViewBag.PendingDepositCount = await _context.Transactions.CountAsync(
                transaction => transaction.TransactionType == TransactionType.Deposit
                    && transaction.ApprovalStatus == ApprovalStatus.Pending);

            ViewBag.SubmittedDisputeCount = await _context.Disputes.CountAsync(
                dispute => dispute.DisputeStatus == DisputeStatus.Submitted);

            ViewBag.PendingInvestmentCount = await _context.Accounts.CountAsync(
                account => account.AccountType == AccountType.Stock
                    && account.ApprovalStatus == ApprovalStatus.Pending);

            return View();
        }

        [HttpGet]
        public async Task<IActionResult> PendingDeposits()
        {
            var deposits = await _context.Transactions
                .Include(transaction => transaction.Account)
                .ThenInclude(account => account.User)
                .Where(transaction => transaction.TransactionType == TransactionType.Deposit
                    && transaction.ApprovalStatus == ApprovalStatus.Pending)
                .OrderBy(transaction => transaction.TransactionDate)
                .ThenBy(transaction => transaction.TransactionID)
                .ToListAsync();

            return View(deposits);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> ApproveDeposit(int id)
        {
            return ReviewDepositAsync(id, ApprovalStatus.Approved, null);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> RejectDeposit(int id, string? comment)
        {
            return ReviewDepositAsync(id, ApprovalStatus.Rejected, comment);
        }

        private async Task<IActionResult> ReviewDepositAsync(
            int id, ApprovalStatus decision, string? comment)
        {
            var strategy = _context.Database.CreateExecutionStrategy();

            var deposit = await strategy.ExecuteAsync<Transaction?>(async () =>
            {
                // Read fresh values if the database retries this operation.
                _context.ChangeTracker.Clear();

                // Keep the pending check and balance update together.
                await using var review = await _context.Database
                    .BeginTransactionAsync(IsolationLevel.Serializable);

                var pendingDeposit = await _context.Transactions
                    .Include(transaction => transaction.Account)
                    .ThenInclude(account => account.User)
                    .FirstOrDefaultAsync(transaction =>
                        transaction.TransactionID == id
                        && transaction.TransactionType == TransactionType.Deposit
                        && transaction.ApprovalStatus == ApprovalStatus.Pending);

                if (pendingDeposit == null)
                {
                    return null;
                }

                pendingDeposit.ApprovalStatus = decision;

                if (decision == ApprovalStatus.Approved)
                {
                    pendingDeposit.Account.Balance += pendingDeposit.Amount;
                }
                else
                {
                    pendingDeposit.Comments = comment?.Trim();
                }

                await _context.SaveChangesAsync();
                await review.CommitAsync();

                return pendingDeposit;
            });

            if (deposit == null)
            {
                TempData["DepositMessage"] = "This deposit is no longer pending.";
                return RedirectToAction(nameof(PendingDeposits));
            }

            string result = decision == ApprovalStatus.Approved ? "approved" : "rejected";
            string body = $"Your deposit of {deposit.Amount:C} was {result}.";

            if (decision == ApprovalStatus.Rejected &&
                !string.IsNullOrWhiteSpace(deposit.Comments))
            {
                body += $" Reason: {deposit.Comments}";
            }

            string? email = deposit.Account.User.Email;
            if (!string.IsNullOrWhiteSpace(email))
            {
                await _emailService.SendEmailAsync(email, $"Deposit {result}", body);
            }

            TempData["DepositMessage"] = $"Deposit {result}.";
            return RedirectToAction(nameof(PendingDeposits));
        }
    }
}