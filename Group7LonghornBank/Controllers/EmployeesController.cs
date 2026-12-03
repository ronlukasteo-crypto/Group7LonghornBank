using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Group7LonghornBank.Controllers
{
    [Authorize(Roles = "Employee,Admin")]
    public class EmployeesController : Controller
    {
        private readonly AppDbContext _context;

        public EmployeesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Home()
        {
            return View();
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Index()
        {
            List<AppUser> items = await _context.Users
                .Where(user => user.UserType != UserType.Customer)
                .OrderBy(user => user.LastName)
                .ThenBy(user => user.FirstName)
                .ToListAsync();

            return View(items);
        }
    }
}