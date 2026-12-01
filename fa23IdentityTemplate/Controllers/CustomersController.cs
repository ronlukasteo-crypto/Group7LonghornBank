using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Milestone6.DAL;
using Milestone6.Models;

namespace Milestone6.Controllers
{
    // TODO: restrict to Employee/Admin in a later milestone
    public class CustomersController : Controller
    {
        private readonly AppDbContext _context;

        public CustomersController(AppDbContext context)
        {
            _context = context;
        }

        // Read-only list page: Index only, no Create/Edit/Details/Delete for this milestone
        public async Task<IActionResult> Index()
        {
            List<AppUser> items = await _context.Users.Where(u => u.UserType == UserType.Customer)
                .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
                .ToListAsync();
            return View(items);
        }
    }
}
