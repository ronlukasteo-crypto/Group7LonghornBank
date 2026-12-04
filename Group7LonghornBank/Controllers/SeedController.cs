using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Group7LonghornBank.Models;
using Group7LonghornBank.DAL;
using System;
using System.Data;

namespace Group7LonghornBank.Controllers
{
    [Authorize(Roles = "Admin")]
    [AutoValidateAntiforgeryToken]
    public class SeedController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ILogger<SeedController> _logger;

        public SeedController(AppDbContext db, UserManager<AppUser> um, RoleManager<IdentityRole> rm,
            ILogger<SeedController> logger)
        {
            _context = db;
            _userManager = um;
            _roleManager = rm;
            _logger = logger;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index()
        {
            if (!User.IsInRole("Admin"))
            {
                if (await _context.Users.AnyAsync())
                {
                    return User.Identity?.IsAuthenticated == true ? Forbid() : Challenge();
                }

                ViewBag.FirstRun = true;
                return View();
            }

            // Counts panel: current row count next to the expected count for every table
            List<SeedCountRow> counts = new List<SeedCountRow>();
            counts.Add(new SeedCountRow { TableName = "Customers (UserType = Customer)", Actual = await _context.Users.CountAsync(u => u.UserType == UserType.Customer), Expected = 51 });
            counts.Add(new SeedCountRow { TableName = "Employees (UserType = Employee or Admin)", Actual = await _context.Users.CountAsync(u => u.UserType != UserType.Customer), Expected = 22 });
            counts.Add(new SeedCountRow { TableName = "   of which Employee", Actual = await _context.Users.CountAsync(u => u.UserType == UserType.Employee), Expected = 10 });
            counts.Add(new SeedCountRow { TableName = "   of which Admin", Actual = await _context.Users.CountAsync(u => u.UserType == UserType.Admin), Expected = 12 });
            counts.Add(new SeedCountRow { TableName = "AspNetUsers (total)", Actual = await _context.Users.CountAsync(), Expected = 73 });
            counts.Add(new SeedCountRow { TableName = "Roles", Actual = await _roleManager.Roles.CountAsync(), Expected = 3 });
            counts.Add(new SeedCountRow { TableName = "StockTypes", Actual = await _context.StockTypes.CountAsync(), Expected = 5 });
            counts.Add(new SeedCountRow { TableName = "Stocks", Actual = await _context.Stocks.CountAsync(), Expected = 21 });
            counts.Add(new SeedCountRow { TableName = "Accounts", Actual = await _context.Accounts.CountAsync(), Expected = 28 });
            counts.Add(new SeedCountRow { TableName = "Transactions", Actual = await _context.Transactions.CountAsync(), Expected = 28 });
            counts.Add(new SeedCountRow { TableName = "StockHoldings", Actual = await _context.StockHoldings.CountAsync(), Expected = 8 });
            counts.Add(new SeedCountRow { TableName = "StockSales", Actual = await _context.StockSales.CountAsync(), Expected = 0 });
            counts.Add(new SeedCountRow { TableName = "Disputes", Actual = await _context.Disputes.CountAsync(), Expected = 3 });

            ViewBag.Counts = counts;
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Bootstrap()
        {
            try
            {
                // Keep the empty-user check and account creation together. The seeder can
                // assign roles to existing matching emails, so first-run setup needs an empty Users table.
                await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                if (await _context.Users.AnyAsync())
                {
                    return RedirectToAction(nameof(Index));
                }

                await Seeding.SeedRoles.AddAllRoles(_roleManager);
                await Seeding.SeedUsers.SeedAllUsers(_userManager, _context);
                await transaction.CommitAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "First-run seeding failed.");
                ViewBag.FirstRun = true;
                ViewBag.BootstrapError = "Setup could not finish. Refresh this page to check whether it is still available, then try again.";
                return View(nameof(Index));
            }

            return RedirectToAction("Login", "Account", new { returnUrl = Url.Action(nameof(Index), "Seed") });
        }

        [HttpPost]
        public async Task<IActionResult> SeedRoles()
        {
            return await RunSeedStep(() => Seeding.SeedRoles.AddAllRoles(_roleManager));
        }

        [HttpPost]
        public async Task<IActionResult> SeedUsers()
        {
            return await RunSeedStep(() => Seeding.SeedUsers.SeedAllUsers(_userManager, _context));
        }

        [HttpPost]
        public async Task<IActionResult> SeedStockTypes()
        {
            return await RunSeedStep(() => Seeding.SeedStockTypes.SeedAllStockTypes(_context));
        }

        [HttpPost]
        public async Task<IActionResult> SeedStocks()
        {
            return await RunSeedStep(() => Seeding.SeedStocks.SeedAllStocks(_context));
        }

        [HttpPost]
        public async Task<IActionResult> SeedAccounts()
        {
            return await RunSeedStep(() => Seeding.SeedAccounts.SeedAllAccounts(_userManager, _context));
        }

        [HttpPost]
        public async Task<IActionResult> SeedTransactions()
        {
            return await RunSeedStep(() => Seeding.SeedTransactions.SeedAllTransactions(_context));
        }

        [HttpPost]
        public async Task<IActionResult> SeedStockHoldings()
        {
            return await RunSeedStep(() => Seeding.SeedStockHoldings.SeedAllStockHoldings(_context));
        }

        [HttpPost]
        public async Task<IActionResult> SeedDisputes()
        {
            return await RunSeedStep(() => Seeding.SeedDisputes.SeedAllDisputes(_userManager, _context));
        }

        // Every button runs through here, so each step has the same try/catch and error page
        private async Task<IActionResult> RunSeedStep(Func<Task> step)
        {
            try
            {
                await step();
            }
            catch (Exception ex)
            {
                //add the error messages to a list of strings: the outer message,
                //then the message of every inner exception
                List<String> errorList = new List<String>();
                Exception? current = ex;
                while (current != null)
                {
                    errorList.Add(current.Message);
                    current = current.InnerException;
                }

                return View("Error", errorList);
            }

            //this is the happy path - seeding worked!
            return View("Confirm");
        }
    }
}
