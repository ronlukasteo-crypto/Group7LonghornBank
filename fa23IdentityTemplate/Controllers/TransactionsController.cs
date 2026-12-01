using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Milestone6.DAL;
using Milestone6.Models;

namespace Milestone6.Controllers
{
    // TODO: restrict to Employee/Admin in a later milestone
    public class TransactionsController : Controller
    {
        private readonly AppDbContext _context;

        public TransactionsController(AppDbContext context)
        {
            _context = context;
        }

        // Read-only list page: Index only, no Create/Edit/Details/Delete for this milestone
        public async Task<IActionResult> Index()
        {
            List<Transaction> items = await _context.Transactions.Include(t => t.Account).ThenInclude(a => a.User).Include(t => t.Disputes)
                .OrderBy(t => t.TransactionID)
                .ToListAsync();
            return View(items);
        }
    }
}
