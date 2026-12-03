//Name: Preston Tu
//Date: 12/02/2026
//Description: Investment account entry and portfolio details (Longhorn Bank, Team 7)

//--PRESTON--
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;
using Group7LonghornBank.Services;

namespace Group7LonghornBank.Controllers
{
    //--PRESTON--
    [Authorize(Roles = "Customer,Employee,Admin")]
    public class PortfolioController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IStockPriceService _stockPriceService;

        //--PRESTON--
        public PortfolioController(AppDbContext context, IStockPriceService stockPriceService)
        {
            _context = context;
            _stockPriceService = stockPriceService;
        }

        //--PRESTON--
        // GET: Portfolio/Index
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Index()
        {
            String strUserName = User.Identity?.Name ?? "";
            AppUser? user = await _context.Users.FirstOrDefaultAsync(u => u.UserName == strUserName);
            if (user == null)
            {
                return View("Error", new String[] { "Your customer profile could not be found." });
            }

            //S5: a customer must apply for a product before using account pages.
            if (await HasAnyAccountAsync(strUserName) == false)
            {
                return RedirectToAction("Apply", "BankAccounts");
            }

            //D10: rejected applications do not prevent a customer from applying again.
            Account? portfolio = await _context.Accounts
                .Where(a => a.User.UserName == strUserName && a.AccountType == AccountType.Stock
                         && a.ApprovalStatus != ApprovalStatus.Rejected)
                .OrderBy(a => a.AccountNumber)
                .FirstOrDefaultAsync();

            //D12: disabled customers may view their account but cannot apply for another one.
            ViewBag.IsProfileActive = user.IsActive;
            if (portfolio == null || portfolio.ApprovalStatus == ApprovalStatus.Pending)
            {
                return View(portfolio);
            }

            return RedirectToAction("Details", new { id = portfolio.AccountID });
        }

        //--PRESTON--
        // GET: Portfolio/Details/5
        public async Task<IActionResult> Details(Int32? id, String? message)
        {
            String strUserName = User.Identity?.Name ?? "";

            //S5: the apply-first gate applies only to customers, not employee/admin lookups.
            if (User.IsInRole("Customer") && await HasAnyAccountAsync(strUserName) == false)
            {
                return RedirectToAction("Apply", "BankAccounts");
            }

            if (id == null)
            {
                return View("Error", new String[] { "Please specify an investment account to view." });
            }

            Account? portfolio = await LoadPortfolioAsync(id.Value);
            if (portfolio == null)
            {
                return View("Error", new String[] { "This investment account does not exist in the database." });
            }

            //P1: customers may see only their own portfolio; employees and admins may see any.
            if (User.IsInRole("Customer") && portfolio.User.UserName != strUserName)
            {
                return View("Error", new String[] { "You are not authorized to view this investment account." });
            }

            PortfolioDetailViewModel portfolioDetailViewModel = new PortfolioDetailViewModel();
            portfolioDetailViewModel.Portfolio = portfolio;

            //--PRESTON--
            //P1: keep separate purchase lots, in FIFO order, but fetch each needed ticker only once.
            portfolioDetailViewModel.Holdings = portfolio.StockHoldings.Where(h => h.SharesRemaining > 0).ToList();
            List<String> tickers = portfolioDetailViewModel.Holdings.Select(h => h.Stock.Ticker).Distinct().ToList();
            foreach (String strTicker in tickers)
            {
                //D8: outside-service failures must leave the holdings visible with unavailable prices.
                try
                {
                    StockQuote? quote = await _stockPriceService.GetQuoteAsync(strTicker);
                    if (quote != null && quote.Price > 0)
                    {
                        portfolioDetailViewModel.Quotes[strTicker] = quote;
                    }
                }
                catch (Exception)
                {
                    //No quote is added, so the page displays Unavailable instead of substituting $0.
                }
            }

            //--PRESTON--
            //P0 model contract: one missing required quote makes the stock and overall totals unavailable.
            portfolioDetailViewModel.StockValue = portfolio.GetStockValue(portfolioDetailViewModel.Quotes);
            if (portfolioDetailViewModel.StockValue != null)
            {
                portfolioDetailViewModel.TotalValue = portfolio.Balance + portfolioDetailViewModel.StockValue.Value;
            }

            //D23: hide inactive transactions; show approval status because pending deposits aren't in Balance.
            portfolioDetailViewModel.RecentCashTransactions = portfolio.Transactions
                .Where(t => t.IsActive).OrderByDescending(t => t.TransactionDate)
                .ThenByDescending(t => t.TransactionID).Take(10).ToList();

            //D10-D12: employees/admins and customers in view-only mode never see trading actions.
            portfolioDetailViewModel.CanTrade = User.IsInRole("Customer") && portfolio.CanUse && portfolio.User.IsActive;
            ViewBag.Message = message;
            return View(portfolioDetailViewModel);
        }

        //--PRESTON--
        //S5: any account status satisfies the apply-first gate; this method never creates records.
        private async Task<Boolean> HasAnyAccountAsync(String strUserName)
        {
            return await _context.Accounts.AnyAsync(a => a.User.UserName == strUserName);
        }

        //--PRESTON--
        //P0/P1: load navigation properties before reading the calculated portfolio properties.
        private async Task<Account?> LoadPortfolioAsync(Int32 intAccountID)
        {
            Account? portfolio = await _context.Accounts
                .Include(a => a.User)
                .Include(a => a.Transactions)
                .Include(a => a.StockHoldings).ThenInclude(h => h.Stock).ThenInclude(s => s.StockType)
                .Include(a => a.StockHoldings).ThenInclude(h => h.StockSales)
                .Include(a => a.StockHoldings).ThenInclude(h => h.FeeTransaction)
                .Include(a => a.StockHoldings).ThenInclude(h => h.PurchaseTransaction)
                .FirstOrDefaultAsync(a => a.AccountID == intAccountID && a.AccountType == AccountType.Stock);

            //P0 contract: use the same FIFO order everywhere, including lots bought on the same day.
            if (portfolio != null)
            {
                portfolio.StockHoldings = portfolio.StockHoldings
                    .OrderBy(h => h.PurchaseDate).ThenBy(h => h.StockHoldingID).ToList();
            }

            return portfolio;
        }
    }
}
