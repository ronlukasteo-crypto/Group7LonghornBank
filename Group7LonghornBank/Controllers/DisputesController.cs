using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;
using Group7LonghornBank.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Group7LonghornBank.Controllers
{
    public class DisputesController : Controller
    {
        private readonly AppDbContext _context;

        // The team guide reserves status value 1 for Accepted.
        private const DisputeStatus AcceptedStatus = (DisputeStatus)1;

        public DisputesController(AppDbContext context)
        {
            _context = context;
        }

        [Authorize(Roles = "Employee,Admin")]
        public async Task<IActionResult> Index()
        {
            List<Dispute> items = await _context.Disputes
                .Include(dispute => dispute.Transaction)
                .Include(dispute => dispute.SubmittedBy)
                .Include(dispute => dispute.ResolvedBy)
                .OrderBy(dispute => dispute.DisputeID)
                .ToListAsync();

            return View(items);
        }

        [HttpGet]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Create(int transactionId)
        {
            string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
            {
                return Challenge();
            }

            var transaction = await FindCustomerTransactionAsync(transactionId, userId);

            if (transaction == null)
            {
                return NotFound();
            }

            bool submitted = TempData.Peek("SubmittedDisputeTransactionId")
                is int submittedId && submittedId == transactionId;

            if (submitted)
            {
                TempData.Remove("SubmittedDisputeTransactionId");
            }
            else if (!CanDispute(transaction))
            {
                return BadRequest("This transaction is not eligible for a dispute.");
            }

            return View(new DisputeCreateViewModel
            {
                TransactionID = transaction.TransactionID,
                Transaction = transaction,
                Submitted = submitted
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Create(DisputeCreateViewModel model)
        {
            string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (userId == null)
            {
                return Challenge();
            }

            if (model.CorrectAmount is decimal amount &&
                (decimal.Round(amount, 2) != amount ||
                 amount < -9999999999999999.99m ||
                 amount > 9999999999999999.99m))
            {
                ModelState.AddModelError(nameof(model.CorrectAmount),
                    "Enter an amount that fits in 16 digits before the decimal and 2 after it.");
            }

            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync<IActionResult>(async () =>
            {
                // NOT FROM CLASS: Serializable keeps the eligibility check and insert
                // together when two submissions arrive for the same transaction.
                _context.ChangeTracker.Clear();
                await using var submission = await _context.Database
                    .BeginTransactionAsync(IsolationLevel.Serializable);

                var transaction = await FindCustomerTransactionAsync(
                    model.TransactionID, userId);

                if (transaction == null)
                {
                    return NotFound();
                }

                if (!CanDispute(transaction))
                {
                    return BadRequest("This transaction is not eligible for a dispute.");
                }

                if (!ModelState.IsValid)
                {
                    model.Transaction = transaction;
                    return View(model);
                }

                _context.Disputes.Add(new Dispute
                {
                    TransactionID = transaction.TransactionID,
                    SubmittedByUserID = userId,
                    CustomerComment = model.CustomerComment!.Trim(),
                    CorrectAmount = model.CorrectAmount!.Value,
                    DeleteRequested = model.DeleteRequested!.Value,
                    DisputeStatus = DisputeStatus.Submitted
                });

                await _context.SaveChangesAsync();
                await submission.CommitAsync();

                TempData["SubmittedDisputeTransactionId"] = transaction.TransactionID;
                return RedirectToAction(nameof(Create),
                    new { transactionId = transaction.TransactionID });
            });
        }

        private Task<Transaction?> FindCustomerTransactionAsync(
            int transactionId, string userId)
        {
            return _context.Transactions
                .AsNoTracking()
                .Include(transaction => transaction.Disputes)
                .FirstOrDefaultAsync(transaction =>
                    transaction.TransactionID == transactionId &&
                    transaction.Account.UserID == userId);
        }

        private static bool CanDispute(Transaction transaction)
        {
            return transaction.IsActive
                && transaction.ApprovalStatus == ApprovalStatus.Approved
                && !transaction.Disputes.Any(dispute =>
                    dispute.DisputeStatus == DisputeStatus.Submitted ||
                    dispute.DisputeStatus == AcceptedStatus);
        }
    }
}