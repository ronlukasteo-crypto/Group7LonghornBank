using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Milestone6.DAL;
using Milestone6.Models;

namespace Milestone6.Controllers
{
    // TODO: restrict to Employee/Admin in a later milestone
    public class StockHoldingsController : Controller
    {
        private readonly AppDbContext _context;

        public StockHoldingsController(AppDbContext context)
        {
            _context = context;
        }

        // Read-only list page: Index only, no Create/Edit/Details/Delete for this milestone
        public async Task<IActionResult> Index()
        {
            List<StockHolding> items = await _context.StockHoldings.Include(h => h.Account).ThenInclude(a => a.User)
                .Include(h => h.Stock)
                .Include(h => h.PurchaseTransaction).ThenInclude(t => t.Account)
                .Include(h => h.StockSales)
                .OrderBy(h => h.StockHoldingID)
                .ToListAsync();
            return View(items);
        }
    }
}
