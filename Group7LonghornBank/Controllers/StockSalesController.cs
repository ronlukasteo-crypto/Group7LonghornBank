using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;

namespace Group7LonghornBank.Controllers
{
    //--SADIEN-- (S8 fix) admin-only: this page lists every customer's data
    [Authorize(Roles = "Admin")]
    public class StockSalesController : Controller
    {
        private readonly AppDbContext _context;

        public StockSalesController(AppDbContext context)
        {
            _context = context;
        }

        // Read-only list page: Index only, no Create/Edit/Details/Delete for this milestone
        public async Task<IActionResult> Index()
        {
            List<StockSale> items = await _context.StockSales.Include(s => s.StockHolding).ThenInclude(h => h.Stock)
                .OrderBy(s => s.StockSaleID)
                .ToListAsync();
            return View(items);
        }
    }
}
