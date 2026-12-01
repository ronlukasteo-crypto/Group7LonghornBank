using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;

namespace Group7LonghornBank.Controllers
{
    // TODO: restrict to Employee/Admin in a later milestone
    public class StockTypesController : Controller
    {
        private readonly AppDbContext _context;

        public StockTypesController(AppDbContext context)
        {
            _context = context;
        }

        // Read-only list page: Index only, no Create/Edit/Details/Delete for this milestone
        public async Task<IActionResult> Index()
        {
            List<StockType> items = await _context.StockTypes.Include(st => st.Stocks)
                .OrderBy(st => st.StockTypeID)
                .ToListAsync();
            return View(items);
        }
    }
}
