//Name: Preston Tu
//Date: 12/02/2026
//Description: Administrator stock type list and entry form (Longhorn Bank, Team 7)

using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;

namespace Group7LonghornBank.Controllers
{
    //--PRESTON--
    [Authorize(Roles = "Admin")]
    public class StockTypesController : Controller
    {
        private readonly AppDbContext _context;

        //--PRESTON--
        public StockTypesController(AppDbContext context)
        {
            _context = context;
        }

        //--PRESTON--
        //GET: StockTypes/Index. Include loads the securities used for each count.
        public async Task<IActionResult> Index(String? message)
        {
            List<StockType> stockTypes = await _context.StockTypes.Include(st => st.Stocks)
                .OrderBy(st => st.TypeName).ToListAsync();
            ViewBag.Message = message;
            return View(stockTypes);
        }

        //--PRESTON--
        //GET: StockTypes/Create.
        [HttpGet]
        public IActionResult Create()
        {
            return View(new StockType());
        }
        //--PRESTON--
        //POST: StockTypes/Create. Q22: admins can add required, unique type names.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("TypeName")] StockType stockType)
        {
            stockType.TypeName = (stockType.TypeName ?? "").Trim();
            if (String.IsNullOrWhiteSpace(stockType.TypeName))
            {
                ModelState.AddModelError("TypeName", "Please enter a stock type name.");
            }
            try
            {
                // NOT FROM CLASS: serializable isolation prevents concurrent requests from adding the same type name.
                using (IDbContextTransaction dbTransaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable))
                {
                    AppUser? admin = await _context.Users.FirstOrDefaultAsync(u => u.UserName == User.Identity!.Name);
                    if (admin == null || admin.IsActive == false)
                    {
                        return View("Error", new String[] { "Your administrator profile is not active. No stock type was added." });
                    }
                    String strNormalizedName = stockType.TypeName.ToUpperInvariant();
                    if (await _context.StockTypes.AnyAsync(st => st.TypeName.ToUpper() == strNormalizedName))
                    {
                        ModelState.AddModelError("TypeName", "That stock type already exists. Please use a different name.");
                    }
                    if (ModelState.IsValid)
                    {
                        _context.StockTypes.Add(stockType);
                        await _context.SaveChangesAsync();
                        await dbTransaction.CommitAsync();
                        return RedirectToAction("Index", new { message = "Stock type " + stockType.TypeName + " was added." });
                    }
                }
            }
            catch (DbUpdateException)
            {
                ViewBag.ErrorMessage = "The stock type could not be saved. Please review and try again.";
            }
            catch (SqlException)
            {
                ViewBag.ErrorMessage = "The database is temporarily unavailable or busy. Please try again.";
            }
            return View(stockType);
        }
    }
}
