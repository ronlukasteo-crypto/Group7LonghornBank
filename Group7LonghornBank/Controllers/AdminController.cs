using System.Threading.Tasks;
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Group7LonghornBank.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;

        public AdminController(AppDbContext context)
        {
            _context = context;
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
    }
}
