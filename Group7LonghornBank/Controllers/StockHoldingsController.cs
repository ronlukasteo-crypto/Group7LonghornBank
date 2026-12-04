using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;

namespace Group7LonghornBank.Controllers
{
    //--SADIEN-- (S8 fix) admin-only: this page lists every customer's data
    [Authorize(Roles = "Admin")]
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
