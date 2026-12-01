using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;

namespace Group7LonghornBank.Controllers
{
    // TODO: restrict to Employee/Admin in a later milestone
    public class StocksController : Controller
    {
        private readonly AppDbContext _context;

        public StocksController(AppDbContext context)
        {
            _context = context;
        }

        // Read-only list page: Index only, no Create/Edit/Details/Delete for this milestone
        public async Task<IActionResult> Index()
        {
            List<Stock> items = await _context.Stocks.Include(s => s.StockType)
                .OrderBy(s => s.StockID)
                .ToListAsync();
            return View(items);
        }
    }
}
