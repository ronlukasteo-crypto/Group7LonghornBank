using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Milestone6.DAL;
using Milestone6.Models;

namespace Milestone6.Controllers
{
    // TODO: restrict to Employee/Admin in a later milestone
    public class DisputesController : Controller
    {
        private readonly AppDbContext _context;

        public DisputesController(AppDbContext context)
        {
            _context = context;
        }

        // Read-only list page: Index only, no Create/Edit/Details/Delete for this milestone
        public async Task<IActionResult> Index()
        {
            List<Dispute> items = await _context.Disputes.Include(d => d.Transaction).Include(d => d.SubmittedBy).Include(d => d.ResolvedBy)
                .OrderBy(d => d.DisputeID)
                .ToListAsync();
            return View(items);
        }
    }
}
