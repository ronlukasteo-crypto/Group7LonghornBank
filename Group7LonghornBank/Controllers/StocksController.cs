//Name: Preston Tu
//Date: 12/02/2026
//Description: Securities catalogue and administrator entry forms (Longhorn Bank, Team 7)

using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;
using Group7LonghornBank.Services;

namespace Group7LonghornBank.Controllers
{
    //--PRESTON--
    //P6: every signed-in role may view securities; only admins may add them.
    [Authorize]
    public class StocksController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IStockPriceService _stockPriceService;

        //--PRESTON--
        public StocksController(AppDbContext context, IStockPriceService stockPriceService)
        {
            _context = context;
            _stockPriceService = stockPriceService;
        }

        //--PRESTON--
        //GET: Stocks/Index. Include loads each security's related type for the table.
        public async Task<IActionResult> Index(String? message)
        {
            //--SADIEN-- (S8 fix) "must apply first": a customer with no accounts goes to Apply (same gate as the other customer pages)
            if (User.IsInRole("Customer") &&
                await _context.Accounts.AnyAsync(a => a.User.UserName == User.Identity.Name) == false)
            {
                return RedirectToAction("Apply", "BankAccounts");
            }

            List<Stock> stocks = await _context.Stocks.Include(s => s.StockType)
                .OrderBy(s => s.Ticker).ToListAsync();
            List<Task<StockQuote?>> quoteRequests = new List<Task<StockQuote?>>();
            foreach (Stock stock in stocks)
            {
                quoteRequests.Add(GetCatalogueQuoteAsync(stock.Ticker));
            }

            // NOT FROM CLASS: Task.WhenAll overlaps quote requests so a list does not wait through each timeout separately.
            StockQuote?[] retrievedQuotes = await Task.WhenAll(quoteRequests);
            Dictionary<Int32, StockQuote> quotes = new Dictionary<Int32, StockQuote>();
            for (Int32 intIndex = 0; intIndex < stocks.Count; intIndex++)
            {
                StockQuote? quote = retrievedQuotes[intIndex];
                if (quote != null && quote.Price > 0)
                {
                    quotes[stocks[intIndex].StockID] = quote;
                }
            }
            ViewBag.Message = message;
            ViewBag.Quotes = quotes;
            return View(stocks);
        }

        //--PRESTON--
        //GET: Stocks/Create. The type choices always come from the database.
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create()
        {
            ViewBag.AllStockTypes = await GetStockTypesSelectListAsync();
            return View(new Stock());
        }

        //--PRESTON--
        //POST: Stocks/Create. P6: only editable scalar properties may be submitted.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Create([Bind("Ticker,StockName,StockTypeID")] Stock stock)
        {
            // NOT FROM CLASS: MVC validates unbound navigation properties too; the controller loads the selected type below.
            ModelState.Remove("StockType");
            stock.Ticker = (stock.Ticker ?? "").Trim().ToUpperInvariant();
            stock.StockName = (stock.StockName ?? "").Trim();
            if (String.IsNullOrWhiteSpace(stock.Ticker))
            {
                ModelState.AddModelError("Ticker", "Please enter a ticker.");
            }
            if (String.IsNullOrWhiteSpace(stock.StockName))
            {
                ModelState.AddModelError("StockName", "Please enter a security name.");
            }

            // Verify the ticker before opening a database transaction.
            if (ModelState.IsValid && await GetCatalogueQuoteAsync(stock.Ticker) is not { Price: > 0 })
            {
                ModelState.AddModelError(nameof(Stock.Ticker),
                    "A current quote could not verify this ticker. Check the symbol or try again when quotes are available.");
            }

            try
            {
                // NOT FROM CLASS: serializable isolation keeps simultaneous duplicate checks and inserts together.
                using (IDbContextTransaction dbTransaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable))
                {
                    AppUser? admin = await _context.Users.FirstOrDefaultAsync(u => u.UserName == User.Identity!.Name);
                    if (admin == null || admin.IsActive == false)
                    {
                        return View("Error", new String[] { "Your administrator profile is not active. No security was added." });
                    }
                    StockType? stockType = await _context.StockTypes.FirstOrDefaultAsync(st => st.StockTypeID == stock.StockTypeID);
                    if (stockType == null)
                    {
                        ModelState.AddModelError("StockTypeID", "Please select an existing stock type.");
                    }
                    if (await _context.Stocks.AnyAsync(s => s.Ticker.ToUpper() == stock.Ticker))
                    {
                        ModelState.AddModelError("Ticker", "That ticker already exists. Please use a different ticker.");
                    }
                    if (ModelState.IsValid)
                    {
                        //HW5: assign the navigation property; EF supplies the foreign key.
                        stock.StockType = stockType!;
                        _context.Stocks.Add(stock);
                        await _context.SaveChangesAsync();
                        await dbTransaction.CommitAsync();
                        return RedirectToAction("Index", new { message = "Security " + stock.Ticker + " was added." });
                    }
                }
            }
            catch (DbUpdateException)
            {
                ViewBag.ErrorMessage = "The security could not be saved. Its ticker may already exist. Please review and try again.";
            }
            catch (SqlException)
            {
                ViewBag.ErrorMessage = "The database is temporarily unavailable or busy. Please try again.";
            }
            ViewBag.AllStockTypes = await GetStockTypesSelectListAsync();
            return View(stock);
        }

        //--PRESTON--
        //HW4/HW5: dropdown values are foreign keys, and labels come from the related table.
        private async Task<SelectList> GetStockTypesSelectListAsync()
        {
            List<StockType> stockTypes = await _context.StockTypes.OrderBy(st => st.TypeName).ToListAsync();
            return new SelectList(stockTypes, "StockTypeID", "TypeName");
        }

        //--PRESTON--
        //D8: keep the catalogue visible when an outside price call fails.
        private async Task<StockQuote?> GetCatalogueQuoteAsync(String strTicker)
        {
            try
            {
                return await _stockPriceService.GetQuoteAsync(strTicker);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
