//Name: Preston Tu
//Date: 12/02/2026
//Description: Investment account entry and portfolio details (Longhorn Bank, Team 7)

//--PRESTON--
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Group7LonghornBank.DAL;
using Group7LonghornBank.Models;
using Group7LonghornBank.Services;
using System.Data;
using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Storage;

namespace Group7LonghornBank.Controllers
{
    //--PRESTON--
    [Authorize(Roles = "Customer,Employee,Admin")]
    public class PortfolioController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IStockPriceService _stockPriceService;
        //--PRESTON--
        private readonly IEmailService _emailService;
        private readonly IDataProtector _purchaseProtector;
        //--PRESTON--
        private readonly IDataProtector _saleProtector;

        //--PRESTON--
        public PortfolioController(AppDbContext context, IStockPriceService stockPriceService,
            IEmailService emailService, IDataProtectionProvider dataProtectionProvider)
        {
            _context = context;
            _stockPriceService = stockPriceService;
            _emailService = emailService;
            // NOT FROM CLASS: Data Protection authenticates quote and review tokens so a hidden field cannot change an order's price or reviewed details.
            _purchaseProtector = dataProtectionProvider.CreateProtector("Group7LonghornBank.P2.Buy.v1");
            //--PRESTON--
            // NOT FROM CLASS: a separate Data Protection purpose prevents purchase tokens from authorizing a sale.
            _saleProtector = dataProtectionProvider.CreateProtector("Group7LonghornBank.P3.Sell.v1");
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
        public async Task<IActionResult> Details(Int32? id, String? message, bool showAllSales = false)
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

            const int recentSaleCount = 5;
            var sales = portfolio.StockHoldings.SelectMany(holding => holding.StockSales)
                .OrderByDescending(sale => sale.SaleDate)
                .ThenByDescending(sale => sale.SaleTransactionID)
                .GroupBy(sale => sale.SaleTransactionID)
                .ToList();
            portfolioDetailViewModel.SaleHistory = showAllSales ? sales : sales.Take(recentSaleCount).ToList();
            portfolioDetailViewModel.HasMoreSales = !showAllSales && sales.Count > recentSaleCount;

            //D10-D12: employees/admins and customers in view-only mode never see trading actions.
            portfolioDetailViewModel.CanTrade = User.IsInRole("Customer") && portfolio.CanUse && portfolio.User.IsActive;
            ViewBag.Message = message;
            return View(portfolioDetailViewModel);
        }

        //--PRESTON--
        // POST: Portfolio/ProcessInvestmentAccounts; Heidi's admin dashboard posts here.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ProcessInvestmentAccounts()
        {
            try
            {
                // NOT FROM CLASS: Serializable isolation keeps each bonus calculation and balance update together when processing overlaps another account change.
                using (IDbContextTransaction dbTransaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable))
                {
                    String strUserName = User.Identity?.Name ?? "";
                    AppUser? admin = await _context.Users.FirstOrDefaultAsync(u => u.UserName == strUserName);
                    //D13: an older login cookie cannot let a terminated admin pay bonuses.
                    if (admin == null || admin.IsActive == false)
                    {
                        return View("Error", new String[] { "An active administrator profile is required to process investment accounts." });
                    }

                    //D9/Q32: recalculate each run; there is no once-per-day or already-paid restriction.
                    List<PortfolioDetailViewModel> results = await BuildInvestmentProcessingPreviewAsync();
                    Dictionary<Int32, Decimal> bonuses = ViewBag.Bonuses;
                    Dictionary<Int32, String> outcomes = ViewBag.ProcessingOutcomes;
                    foreach (PortfolioDetailViewModel result in results)
                    {
                        Account portfolio = result.Portfolio;
                        if (bonuses.ContainsKey(portfolio.AccountID) == false)
                        {
                            continue;
                        }

                        //D9: record the bonus as its own approved transaction, not a deposit or a fee.
                        Transaction bonus = new Transaction();
                        bonus.Account = portfolio;
                        bonus.Amount = bonuses[portfolio.AccountID];
                        bonus.TransactionDate = DateTime.Today;
                        bonus.TransactionType = TransactionType.Bonus;
                        bonus.Description = "Balanced Portfolio Bonus";
                        bonus.ApprovalStatus = ApprovalStatus.Approved;
                        bonus.IsActive = true;
                        _context.Transactions.Add(bonus);
                        portfolio.Balance += bonus.Amount;
                        outcomes[portfolio.AccountID] = "Paid";
                    }

                    //All qualifying balances and ledger rows succeed together; skipped accounts are untouched.
                    if (bonuses.Count > 0)
                    {
                        await _context.SaveChangesAsync();
                    }
                    await dbTransaction.CommitAsync();
                    ViewBag.IsPreview = false;
                    return View("ProcessResults", results);
                }
            }
            catch (OverflowException)
            {
                return View("Error", new String[] { "The bonus run could not be completed because an account value was too large. No bonuses were saved." });
            }
            catch (DbUpdateException)
            {
                return View("Error", new String[] { "The bonus run could not be completed. No bonuses were saved. Please reopen the admin dashboard before trying again." });
            }
            catch (Microsoft.Data.SqlClient.SqlException)
            {
                return View("Error", new String[] { "The bonus run could not be completed because account data changed or the database was unavailable. Please reopen the admin dashboard before trying again." });
            }
        }

        //--PRESTON--
        //P5/D9: read-only valuation of every approved portfolio, including inactive accounts.
        private async Task<List<PortfolioDetailViewModel>> BuildInvestmentProcessingPreviewAsync()
        {
            List<Account> portfolios = await _context.Accounts
                .Include(a => a.User)
                .Include(a => a.StockHoldings).ThenInclude(h => h.Stock).ThenInclude(s => s.StockType)
                .Include(a => a.StockHoldings).ThenInclude(h => h.StockSales)
                .Where(a => a.AccountType == AccountType.Stock && a.ApprovalStatus == ApprovalStatus.Approved)
                .OrderBy(a => a.AccountNumber)
                .ToListAsync();
            List<PortfolioDetailViewModel> results = new List<PortfolioDetailViewModel>();
            Dictionary<Int32, Decimal> bonuses = new Dictionary<Int32, Decimal>();
            Dictionary<Int32, Decimal> startingBalances = new Dictionary<Int32, Decimal>();
            Dictionary<Int32, String> outcomes = new Dictionary<Int32, String>();
            Dictionary<String, StockQuote?> retrievedQuotes = new Dictionary<String, StockQuote?>();

            foreach (Account portfolio in portfolios)
            {
                PortfolioDetailViewModel result = new PortfolioDetailViewModel();
                result.Portfolio = portfolio;
                result.Holdings = portfolio.StockHoldings.Where(h => h.SharesRemaining > 0)
                    .OrderBy(h => h.PurchaseDate).ThenBy(h => h.StockHoldingID).ToList();
                results.Add(result);
                startingBalances[portfolio.AccountID] = portfolio.Balance;
                if (portfolio.IsBalanced == false)
                {
                    outcomes[portfolio.AccountID] = "Skipped: unbalanced portfolio";
                    continue;
                }

                //D8: request each distinct ticker once for the run, including failed quotes.
                foreach (String strTicker in result.Holdings.Select(h => h.Stock.Ticker).Distinct())
                {
                    if (retrievedQuotes.ContainsKey(strTicker) == false)
                    {
                        retrievedQuotes[strTicker] = await GetTradeQuoteAsync(strTicker);
                    }
                    StockQuote? quote = retrievedQuotes[strTicker];
                    if (quote != null && quote.Price > 0)
                    {
                        result.Quotes[strTicker] = quote;
                    }
                }
                try
                {
                    result.StockValue = portfolio.GetStockValue(result.Quotes);
                    if (result.StockValue == null)
                    {
                        outcomes[portfolio.AccountID] = "Skipped: price unavailable";
                        continue;
                    }
                    result.TotalValue = portfolio.Balance + result.StockValue.Value;
                    //D9: 10% of cash plus remaining stock value before the bonus, rounded to cents.
                    bonuses[portfolio.AccountID] = Math.Round(Account.BONUS_RATE * result.TotalValue.Value, 2);
                    outcomes[portfolio.AccountID] = "Ready";
                }
                catch (OverflowException)
                {
                    result.StockValue = null;
                    result.TotalValue = null;
                    outcomes[portfolio.AccountID] = "Skipped: portfolio value is too large to calculate";
                }
            }

            //HW4 ViewBag pattern: display values only; later processing recalculates them on the server.
            ViewBag.Bonuses = bonuses;
            ViewBag.StartingBalances = startingBalances;
            ViewBag.ProcessingOutcomes = outcomes;
            ViewBag.IsPreview = true;
            return results;
        }

        //--PRESTON--
        // GET: Portfolio/PendingApplications; show every pending investment application, including inactive accounts.
        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PendingApplications(String? message)
        {
            //P4/D10: match the pending investment count on Heidi's admin dashboard.
            List<Account> applications = await _context.Accounts
                .Include(a => a.User)
                .Where(a => a.AccountType == AccountType.Stock && a.ApprovalStatus == ApprovalStatus.Pending)
                .OrderBy(a => a.AccountNumber)
                .ToListAsync();

            ViewBag.Message = message;
            return View(applications);
        }

        //--PRESTON--
        // POST: Portfolio/Approve/5; only admins may approve a pending investment application.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Approve(Int32? id)
        {
            return await ReviewInvestmentApplicationAsync(id, ApprovalStatus.Approved);
        }

        //--PRESTON--
        // POST: Portfolio/Reject/5; rejection lets the customer apply again under D10.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Reject(Int32? id)
        {
            return await ReviewInvestmentApplicationAsync(id, ApprovalStatus.Rejected);
        }

        //--PRESTON--
        //P4: change only the pending application's decision and reviewing admin, never its cash or active flag.
        private async Task<IActionResult> ReviewInvestmentApplicationAsync(Int32? intAccountID, ApprovalStatus decision)
        {
            if (intAccountID == null)
            {
                return View("Error", new String[] { "Please specify an investment application to review." });
            }
            try
            {
                // NOT FROM CLASS: Serializable isolation keeps two admins from reviewing the same pending application at the same time.
                using (IDbContextTransaction dbTransaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable))
                {
                    String strUserName = User.Identity?.Name ?? "";
                    AppUser? admin = await _context.Users.FirstOrDefaultAsync(u => u.UserName == strUserName);
                    //D13: a terminated admin cannot submit a decision using an older login cookie.
                    if (admin == null || admin.IsActive == false)
                    {
                        return View("Error", new String[] { "An active administrator profile is required to review investment applications." });
                    }
                    Account? application = await _context.Accounts
                        .FirstOrDefaultAsync(a => a.AccountID == intAccountID && a.AccountType == AccountType.Stock);
                    if (application == null)
                    {
                        return View("Error", new String[] { "This investment application does not exist in the database." });
                    }
                    if (application.ApprovalStatus != ApprovalStatus.Pending)
                    {
                        return View("Error", new String[] { "This investment application is no longer pending. No changes were made." });
                    }

                    //HW5: set the reviewing user's navigation property so EF supplies ReviewedByUserID.
                    application.ApprovalStatus = decision;
                    application.ReviewedBy = admin;
                    await _context.SaveChangesAsync();
                    await dbTransaction.CommitAsync();

                    String strDecision = "approved";
                    if (decision == ApprovalStatus.Rejected)
                    {
                        strDecision = "rejected. The customer may apply again";
                    }
                    return RedirectToAction("PendingApplications", new
                    {
                        message = "Investment application " + application.AccountNumber + " was " + strDecision + "."
                    });
                }
            }
            catch (DbUpdateException)
            {
                return View("Error", new String[] { "The application could not be reviewed. No changes were saved. Please reopen the pending list and try again." });
            }
            catch (Microsoft.Data.SqlClient.SqlException)
            {
                return View("Error", new String[] { "The application could not be reviewed because it changed or the database was unavailable. Please reopen the pending list before trying again." });
            }
        }

        //--PRESTON--
        // GET: Portfolio/Sell/5; this only displays holdings and never places a sale.
        [HttpGet]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Sell(Int32? id, Int32? stockId)
        {
            String strUserName = User.Identity?.Name ?? "";
            if (await HasAnyAccountAsync(strUserName) == false)
            {
                return RedirectToAction("Apply", "BankAccounts");
            }
            if (id == null)
            {
                return View("Error", new String[] { "Please specify an investment account for this sale." });
            }
            Account? portfolio = await LoadPortfolioAsync(id.Value);
            if (portfolio == null || portfolio.User.UserName != strUserName)
            {
                return View("Error", new String[] { "You are not authorized to sell stock from this investment account." });
            }
            //D10-D12: trading requires the owning customer's usable portfolio and active profile.
            if (portfolio.CanUse == false || portfolio.User.IsActive == false)
            {
                return View("Error", new String[] { "Sales require an active profile and an active, approved investment account." });
            }
            SellStockViewModel sellStockViewModel = new SellStockViewModel();
            sellStockViewModel.PortfolioID = portfolio.AccountID;
            sellStockViewModel.StockID = stockId;
            sellStockViewModel.Shares = 1;
            sellStockViewModel.SaleDate = DateTime.Today;
            await PopulateSaleFormAsync(sellStockViewModel, portfolio);
            if (stockId != null && sellStockViewModel.Holdings.Any(h => h.StockID == stockId) == false)
            {
                ModelState.AddModelError("StockID", "Please choose a stock with remaining shares in this portfolio.");
            }
            return View(sellStockViewModel);
        }

        //--PRESTON--
        // POST: Portfolio/Sell; validate and show the FIFO summary without saving.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Sell(SellStockViewModel sellStockViewModel)
        {
            return await ReviewOrSaveSaleAsync(sellStockViewModel, false);
        }

        //--PRESTON--
        // POST: Portfolio/ConfirmSale; every posted fact and current balance is checked again.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> ConfirmSale(SellStockViewModel sellStockViewModel)
        {
            try
            {
                // NOT FROM CLASS: Serializable isolation prevents concurrent sales from spending the same shares or cash; disposal rolls back failures.
                using (IDbContextTransaction dbTransaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable))
                {
                    IActionResult result = await ReviewOrSaveSaleAsync(sellStockViewModel, true);
                    await dbTransaction.CommitAsync();
                    return result;
                }
            }
            catch (DbUpdateException)
            {
                return View("Error", new String[] { "Your sale could not be completed. Nothing was saved. Please reopen your portfolio and review the order again." });
            }
            catch (Microsoft.Data.SqlClient.SqlException)
            {
                return View("Error", new String[] { "Your sale could not be completed because account data changed or the database was unavailable. Please reopen your portfolio before trying again." });
            }
        }

        //--PRESTON--
        //P3/D3/D7/D8: calculate the FIFO allocation before adding any database records.
        private async Task<IActionResult> ReviewOrSaveSaleAsync(SellStockViewModel sellStockViewModel, Boolean bolConfirm)
        {
            String strUserName = User.Identity?.Name ?? "";
            if (await HasAnyAccountAsync(strUserName) == false)
            {
                return RedirectToAction("Apply", "BankAccounts");
            }
            Account? portfolio = await LoadPortfolioAsync(sellStockViewModel.PortfolioID);
            if (portfolio == null || portfolio.User.UserName != strUserName)
            {
                return View("Error", new String[] { "You are not authorized to sell stock from this investment account." });
            }
            if (portfolio.CanUse == false || portfolio.User.IsActive == false)
            {
                return View("Error", new String[] { "Sales require an active profile and an active, approved investment account." });
            }
            if (ModelState.IsValid == false)
            {
                return await SaleFormWithErrorAsync(sellStockViewModel, portfolio, "Please correct the highlighted fields.");
            }

            //LoadPortfolioAsync already orders by PurchaseDate, then StockHoldingID, including prior StockSales.
            List<StockHolding> holdings = portfolio.StockHoldings
                .Where(h => h.StockID == sellStockViewModel.StockID && h.SharesRemaining > 0).ToList();
            Int64 lngAvailable = holdings.Sum(h => Convert.ToInt64(h.SharesRemaining));
            if (holdings.Count == 0 || sellStockViewModel.Shares!.Value > lngAvailable)
            {
                ModelState.AddModelError("Shares", "Choose a stock you own and sell between 1 and " + lngAvailable + " whole shares.");
                return await SaleFormWithErrorAsync(sellStockViewModel, portfolio, "The requested shares are not available in this portfolio.");
            }

            Stock stock = holdings[0].Stock;
            StockQuote? quote = await GetTradeQuoteAsync(stock.Ticker);
            if (quote == null || quote.Price <= 0)
            {
                return await SaleFormWithErrorAsync(sellStockViewModel, portfolio,
                    "Current stock prices are temporarily unavailable. Please try again later.");
            }
            Decimal? decDisplayedPrice = ReadDisplayedSalePrice(sellStockViewModel, portfolio, stock.StockID);
            if (decDisplayedPrice == null || decDisplayedPrice.Value != quote.Price)
            {
                String strMessage = decDisplayedPrice == null
                    ? "Please review the current price and submit the sale again."
                    : "The price changed to " + quote.Price.ToString("C") + ". Please review and submit again.";
                return await SaleFormWithErrorAsync(sellStockViewModel, portfolio, strMessage);
            }

            sellStockViewModel.Portfolio = portfolio;
            sellStockViewModel.SelectedStockName = stock.StockName + " (" + stock.Ticker + ")";
            sellStockViewModel.SharesAvailable = lngAvailable;
            sellStockViewModel.SharesRemainingAfter = lngAvailable - sellStockViewModel.Shares.Value;
            sellStockViewModel.CurrentPrice = quote.Price;
            sellStockViewModel.Quotes = new Dictionary<String, StockQuote> { { stock.Ticker, quote } };
            sellStockViewModel.SaleLots = new List<StockSale>();
            sellStockViewModel.FifoCost = 0m;
            Int32 intStillNeeded = sellStockViewModel.Shares.Value;
            try
            {
                foreach (StockHolding holding in holdings)
                {
                    if (intStillNeeded == 0) break;
                    //D3: every lot actually sold must have been purchased on or before the sale date.
                    if (sellStockViewModel.SaleDate!.Value.Date < holding.PurchaseDate.Date)
                    {
                        ModelState.AddModelError("SaleDate", "The sale date cannot be before " + holding.PurchaseDate.ToString("MM/dd/yyyy")
                            + ", the purchase date of a lot this FIFO sale needs.");
                        return await SaleFormWithErrorAsync(sellStockViewModel, portfolio, "Please choose a sale date on or after every purchase lot used.");
                    }
                    Int32 intFromLot = Math.Min(intStillNeeded, holding.SharesRemaining);
                    StockSale sale = new StockSale();
                    sale.StockHolding = holding;
                    sale.SharesSold = intFromLot;
                    sale.SalePrice = quote.Price;
                    sale.SaleDate = sellStockViewModel.SaleDate.Value.Date;
                    sellStockViewModel.SaleLots.Add(sale);
                    sellStockViewModel.FifoCost += intFromLot * holding.PurchasePrice;
                    intStillNeeded -= intFromLot;
                }
                sellStockViewModel.Proceeds = sellStockViewModel.Shares.Value * quote.Price;
                sellStockViewModel.NetProfit = sellStockViewModel.Proceeds - sellStockViewModel.FifoCost - Account.SALE_FEE;
                sellStockViewModel.CashAfter = portfolio.Balance + sellStockViewModel.Proceeds - Account.SALE_FEE;
            }
            catch (OverflowException)
            {
                return await SaleFormWithErrorAsync(sellStockViewModel, portfolio, "This sale is too large. Please enter fewer shares.");
            }
            //Q46: zero starting cash is allowed when proceeds cover the $15 fee.
            if (sellStockViewModel.CashAfter < 0)
            {
                await SendInsufficientFundsEmailAsync(portfolio.User, portfolio, Account.SALE_FEE,
                    "You tried to sell " + sellStockViewModel.Shares.Value + " shares of " + stock.Ticker
                    + ". Sale proceeds of " + sellStockViewModel.Proceeds.ToString("C") + " plus investment cash could not cover the sale fee.");
                return await SaleFormWithErrorAsync(sellStockViewModel, portfolio,
                    "Insufficient funds: investment cash plus sale proceeds must cover the $15.00 sale fee. Nothing was saved.");
            }

            String strOrderFacts = GetSaleOrderFacts(sellStockViewModel, portfolio, holdings);
            if (bolConfirm == false || IsCurrentSaleReview(sellStockViewModel.ReviewToken, strOrderFacts) == false)
            {
                // NOT FROM CLASS: authenticate the reviewed inputs, balances, quote, and remaining lots for up to ten minutes.
                sellStockViewModel.ReviewToken = _saleProtector.Protect(JsonSerializer.Serialize(new String[]
                {
                    DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), strOrderFacts
                }));
                if (bolConfirm)
                {
                    ViewBag.ErrorMessage = "The order, shares, balance, or review changed or expired. Please review and confirm again. Nothing was saved.";
                }
                return View("ConfirmSale", sellStockViewModel);
            }

            //D21: preserve full proceeds and post the $15 fee separately; comments remain customer-entered.
            Transaction deposit = new Transaction();
            deposit.Account = portfolio;
            deposit.Amount = sellStockViewModel.Proceeds;
            deposit.TransactionDate = sellStockViewModel.SaleDate!.Value.Date;
            deposit.TransactionType = TransactionType.Deposit;
            deposit.Description = "Stock Sale - " + stock.StockName + "; Shares sold: " + sellStockViewModel.Shares.Value
                + "; Purchase prices: " + String.Join(", ", sellStockViewModel.SaleLots.Select(s => s.SharesSold + " @ " + s.StockHolding.PurchasePrice.ToString("C")))
                + "; Current price: " + quote.Price.ToString("C") + "; Total gain/loss after fee: " + sellStockViewModel.NetProfit.ToString("C");
            deposit.Comments = sellStockViewModel.Comments;
            deposit.ApprovalStatus = ApprovalStatus.Approved;
            deposit.IsActive = true;

            Transaction fee = new Transaction();
            fee.Account = portfolio;
            fee.Amount = -Account.SALE_FEE;
            fee.TransactionDate = sellStockViewModel.SaleDate.Value.Date;
            fee.TransactionType = TransactionType.Fee;
            fee.Description = "Fee for sale of " + stock.StockName;
            fee.ApprovalStatus = ApprovalStatus.Approved;
            fee.IsActive = true;

            //HW5: navigation properties let EF fill the transaction foreign keys in one atomic save.
            foreach (StockSale sale in sellStockViewModel.SaleLots)
            {
                sale.SaleTransaction = deposit;
                sale.SaleFeeTransaction = fee;
                _context.StockSales.Add(sale);
            }
            _context.Transactions.Add(deposit);
            _context.Transactions.Add(fee);
            portfolio.Balance = sellStockViewModel.CashAfter;
            await _context.SaveChangesAsync();
            return RedirectToAction("Details", new { id = portfolio.AccountID, message = "Your sale of "
                + sellStockViewModel.Shares.Value + " shares of " + stock.Ticker + " was completed." });
        }

        //--PRESTON--
        //P3: preserve inputs and regenerate current quotes after a failed review or confirmation.
        private async Task<IActionResult> SaleFormWithErrorAsync(SellStockViewModel sellStockViewModel, Account portfolio, String strMessage)
        {
            await PopulateSaleFormAsync(sellStockViewModel, portfolio);
            ViewBag.ErrorMessage = strMessage;
            return View("Sell", sellStockViewModel);
        }

        //--PRESTON--
        // NOT FROM CLASS: a protected JSON quote prevents posted prices or another customer's token from authorizing a sale.
        private Decimal? ReadDisplayedSalePrice(SellStockViewModel sellStockViewModel, Account portfolio, Int32 intStockID)
        {
            try
            {
                if (sellStockViewModel.DisplayedQuotes.ContainsKey(intStockID) == false) return null;
                String[]? fields = JsonSerializer.Deserialize<String[]>(
                    _saleProtector.Unprotect(sellStockViewModel.DisplayedQuotes[intStockID]));
                Decimal decPrice;
                if (fields == null || fields.Length != 4 || fields[0] != portfolio.UserID
                    || fields[1] != portfolio.AccountID.ToString(CultureInfo.InvariantCulture)
                    || fields[2] != intStockID.ToString(CultureInfo.InvariantCulture)
                    || Decimal.TryParse(fields[3], NumberStyles.Number, CultureInfo.InvariantCulture, out decPrice) == false)
                {
                    return null;
                }
                return decPrice;
            }
            catch (Exception)
            {
                return null;
            }
        }

        //--PRESTON--
        //P3: bind the review to all inputs and the current FIFO inventory, not just the share count.
        private String GetSaleOrderFacts(SellStockViewModel sellStockViewModel, Account portfolio, List<StockHolding> holdings)
        {
            List<String> facts = new List<String>
            {
                portfolio.UserID, portfolio.AccountID.ToString(CultureInfo.InvariantCulture),
                sellStockViewModel.StockID!.Value.ToString(CultureInfo.InvariantCulture),
                sellStockViewModel.Shares!.Value.ToString(CultureInfo.InvariantCulture),
                sellStockViewModel.SaleDate!.Value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                sellStockViewModel.Comments ?? "", sellStockViewModel.CurrentPrice.ToString(CultureInfo.InvariantCulture),
                portfolio.Balance.ToString(CultureInfo.InvariantCulture)
            };
            foreach (StockHolding holding in holdings)
            {
                facts.Add(holding.StockHoldingID.ToString(CultureInfo.InvariantCulture));
                facts.Add(holding.SharesRemaining.ToString(CultureInfo.InvariantCulture));
                facts.Add(holding.PurchasePrice.ToString(CultureInfo.InvariantCulture));
                facts.Add(holding.PurchaseDate.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
            }
            return JsonSerializer.Serialize(facts);
        }

        //--PRESTON--
        // NOT FROM CLASS: only an authentic, matching review issued within ten minutes can reach SaveChanges.
        private Boolean IsCurrentSaleReview(String? strToken, String strOrderFacts)
        {
            try
            {
                if (String.IsNullOrWhiteSpace(strToken)) return false;
                String[]? fields = JsonSerializer.Deserialize<String[]>(_saleProtector.Unprotect(strToken));
                DateTime datIssued;
                return fields != null && fields.Length == 2 && fields[1] == strOrderFacts
                    && DateTime.TryParse(fields[0], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out datIssued)
                    && datIssued <= DateTime.UtcNow && datIssued >= DateTime.UtcNow.AddMinutes(-10);
            }
            catch (Exception)
            {
                return false;
            }
        }

        //--PRESTON--
        // GET: Portfolio/LotDetails/5; customers see their own lots, staff may view any lot.
        [HttpGet]
        public async Task<IActionResult> LotDetails(Int32? id)
        {
            String strUserName = User.Identity?.Name ?? "";
            if (User.IsInRole("Customer") && await HasAnyAccountAsync(strUserName) == false)
            {
                return RedirectToAction("Apply", "BankAccounts");
            }
            if (id == null)
            {
                return View("Error", new String[] { "Please specify a purchase lot to view." });
            }
            StockHolding? holding = await _context.StockHoldings
                .Include(h => h.Account).ThenInclude(a => a.User)
                .Include(h => h.Stock).ThenInclude(s => s.StockType)
                .Include(h => h.PurchaseTransaction).ThenInclude(t => t.Account)
                .Include(h => h.StockSales)
                .FirstOrDefaultAsync(h => h.StockHoldingID == id);
            if (holding == null || holding.Account.AccountType != AccountType.Stock)
            {
                return View("Error", new String[] { "This purchase lot does not exist in an investment account." });
            }
            if (User.IsInRole("Customer") && holding.Account.User.UserName != strUserName)
            {
                return View("Error", new String[] { "You are not authorized to view this purchase lot." });
            }
            SellStockViewModel sellStockViewModel = new SellStockViewModel();
            sellStockViewModel.Portfolio = holding.Account;
            sellStockViewModel.PortfolioID = holding.AccountID;
            sellStockViewModel.Holding = holding;
            sellStockViewModel.StockID = holding.StockID;
            sellStockViewModel.CanTrade = User.IsInRole("Customer") && holding.Account.CanUse
                && holding.Account.User.IsActive && holding.SharesRemaining > 0;
            StockQuote? quote = await GetTradeQuoteAsync(holding.Stock.Ticker);
            //D8: never substitute a zero price or calculate gains when the service is unavailable.
            if (quote != null && quote.Price > 0)
            {
                sellStockViewModel.Quotes[holding.Stock.Ticker] = quote;
                sellStockViewModel.PriceChange = quote.Price - holding.PurchasePrice;
                if (holding.PurchasePrice > 0)
                {
                    sellStockViewModel.PriceChangePercent = sellStockViewModel.PriceChange.Value / holding.PurchasePrice * 100m;
                }
                sellStockViewModel.RemainingGainLoss = sellStockViewModel.PriceChange.Value * holding.SharesRemaining;
            }
            return View(sellStockViewModel);
        }

        //--PRESTON--
        //P3: preserve separate lots in FIFO order and offer only securities with remaining shares.
        private async Task PopulateSaleFormAsync(SellStockViewModel sellStockViewModel, Account portfolio)
        {
            sellStockViewModel.Portfolio = portfolio;
            sellStockViewModel.Holdings = portfolio.StockHoldings.Where(h => h.SharesRemaining > 0).ToList();
            sellStockViewModel.Quotes = new Dictionary<String, StockQuote>();
            sellStockViewModel.DisplayedQuotes = new Dictionary<Int32, String>();
            sellStockViewModel.ReviewToken = null;
            List<Stock> stocks = sellStockViewModel.Holdings.Select(h => h.Stock)
                .Distinct().OrderBy(s => s.StockName).ToList();
            foreach (Stock stock in stocks)
            {
                StockQuote? quote = await GetTradeQuoteAsync(stock.Ticker);
                if (quote != null && quote.Price > 0)
                {
                    sellStockViewModel.Quotes[stock.Ticker] = quote;
                    // NOT FROM CLASS: authenticate the displayed quote's customer, portfolio, stock, and price.
                    sellStockViewModel.DisplayedQuotes[stock.StockID] = _saleProtector.Protect(JsonSerializer.Serialize(new String[]
                    {
                        portfolio.UserID, portfolio.AccountID.ToString(CultureInfo.InvariantCulture),
                        stock.StockID.ToString(CultureInfo.InvariantCulture), quote.Price.ToString(CultureInfo.InvariantCulture)
                    }));
                }
            }
            //HW4 SelectList: missing quotes stay visible in the table but cannot be selected for sale.
            List<Stock> availableStocks = stocks.Where(s => sellStockViewModel.Quotes.ContainsKey(s.Ticker)).ToList();
            ViewBag.SaleStocks = new SelectList(availableStocks, "StockID", "StockName", sellStockViewModel.StockID);
        }

        //--PRESTON--
        // GET: Portfolio/Buy/5; optional route values prefill the form without placing an order (P2/L7).
        [HttpGet]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Buy(Int32? id, Int32? stockId, Int32? shares, Int32? fundingAccountId)
        {
            String strUserName = User.Identity?.Name ?? "";

            //S5: customers with no accounts must apply before visiting account pages.
            if (await HasAnyAccountAsync(strUserName) == false)
            {
                return RedirectToAction("Apply", "BankAccounts");
            }

            if (id == null)
            {
                return View("Error", new String[] { "Please specify an investment account for this purchase." });
            }

            Account? portfolio = await LoadPortfolioAsync(id.Value);
            if (portfolio == null)
            {
                return View("Error", new String[] { "This investment account does not exist in the database." });
            }

            //D10-D12: ownership, approval, account status, and profile status are server-side checks.
            if (portfolio.User.UserName != strUserName)
            {
                return View("Error", new String[] { "You are not authorized to buy stock for this investment account." });
            }
            if (portfolio.User.IsActive == false)
            {
                return View("Error", new String[] { "Your profile is disabled. You can view your accounts but can't make changes." });
            }
            if (portfolio.CanUse == false)
            {
                return View("Error", new String[] { "Stock purchases require an active, approved investment account." });
            }

            BuyStockViewModel buyStockViewModel = new BuyStockViewModel();
            buyStockViewModel.PortfolioID = portfolio.AccountID;
            buyStockViewModel.StockID = stockId;
            buyStockViewModel.Shares = shares ?? 1;
            buyStockViewModel.FundingAccountID = fundingAccountId ?? portfolio.AccountID;
            buyStockViewModel.TransactionDate = DateTime.Today;
            await PopulateBuyFormAsync(buyStockViewModel, portfolio);
            return View(buyStockViewModel);
        }

        //--PRESTON--
        // POST: Portfolio/Buy; the first submission reviews, and a second explicit confirmation saves.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Customer")]
        public async Task<IActionResult> Buy(BuyStockViewModel buyStockViewModel, Boolean confirmPurchase = false)
        {
            if (confirmPurchase == false)
            {
                return await ReviewOrSaveBuyAsync(buyStockViewModel, false);
            }

            try
            {
                // NOT FROM CLASS: Serializable isolation keeps concurrent confirmations from spending the same balances; disposal rolls back a failed attempt.
                using (IDbContextTransaction dbTransaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable))
                {
                    IActionResult result = await ReviewOrSaveBuyAsync(buyStockViewModel, true);
                    await dbTransaction.CommitAsync();
                    return result;
                }
            }
            catch (DbUpdateException)
            {
                return View("Error", new String[] { "Your purchase could not be completed. Nothing was charged. Please reopen your portfolio and review the order again." });
            }
            catch (Microsoft.Data.SqlClient.SqlException)
            {
                return View("Error", new String[] { "Your purchase could not be completed because account data changed or the database was unavailable. Please reopen your portfolio before trying again." });
            }
        }

        //--PRESTON--
        //P2: repeat every rule on review and confirmation; no entity is added until all checks pass.
        private async Task<IActionResult> ReviewOrSaveBuyAsync(BuyStockViewModel buyStockViewModel, Boolean bolConfirm)
        {
            String strUserName = User.Identity?.Name ?? "";
            if (await HasAnyAccountAsync(strUserName) == false)
            {
                return RedirectToAction("Apply", "BankAccounts");
            }

            Account? portfolio = await LoadPortfolioAsync(buyStockViewModel.PortfolioID);
            if (portfolio == null || portfolio.User.UserName != strUserName)
            {
                return View("Error", new String[] { "You are not authorized to buy stock for this investment account." });
            }
            if (portfolio.User.IsActive == false || portfolio.CanUse == false)
            {
                return View("Error", new String[] { "Purchases require an active profile and an active, approved investment account." });
            }

            if (ModelState.IsValid == false)
            {
                return await BuyFormWithErrorAsync(buyStockViewModel, portfolio, "Please correct the highlighted fields.");
            }
            if (buyStockViewModel.TransactionDate!.Value.Date < DateTime.Today)
            {
                ModelState.AddModelError("TransactionDate", "Stock purchases must be dated today or later.");
                return await BuyFormWithErrorAsync(buyStockViewModel, portfolio, "Please choose today or a future purchase date.");
            }

            //P2: validate posted IDs against the current customer's usable accounts, not the dropdown.
            Account? fundingAccount = await _context.Accounts.FirstOrDefaultAsync(a =>
                a.AccountID == buyStockViewModel.FundingAccountID && a.User.UserName == strUserName && a.IsActive
                && (a.AccountType == AccountType.Checking || a.AccountType == AccountType.Savings
                    || (a.AccountID == portfolio.AccountID && a.AccountType == AccountType.Stock
                        && a.ApprovalStatus == ApprovalStatus.Approved)));
            if (fundingAccount == null)
            {
                ModelState.AddModelError("FundingAccountID", "Choose your active checking, savings, or this portfolio's cash. An IRA cannot fund stock purchases.");
                return await BuyFormWithErrorAsync(buyStockViewModel, portfolio, "The selected funding account cannot be used.");
            }

            Stock? stock = await _context.Stocks.FirstOrDefaultAsync(s => s.StockID == buyStockViewModel.StockID);
            if (stock == null)
            {
                ModelState.AddModelError("StockID", "Please choose an available security.");
                return await BuyFormWithErrorAsync(buyStockViewModel, portfolio, "The selected security could not be found.");
            }

            //D8/Q33: get the price from the service again; never charge a posted price.
            StockQuote? quote = await GetTradeQuoteAsync(stock.Ticker);
            if (quote == null || quote.Price <= 0)
            {
                return await BuyFormWithErrorAsync(buyStockViewModel, portfolio,
                    "Current stock prices are temporarily unavailable. Please try again later.");
            }
            Decimal? decDisplayedPrice = ReadDisplayedBuyPrice(buyStockViewModel, portfolio, stock.StockID);
            if (decDisplayedPrice == null || decDisplayedPrice.Value != quote.Price)
            {
                String strMessage = decDisplayedPrice == null
                    ? "Please review the current price and submit the order again."
                    : "The price changed to " + quote.Price.ToString("C") + ". Please review and submit again.";
                return await BuyFormWithErrorAsync(buyStockViewModel, portfolio, strMessage);
            }

            Decimal decShareCost;
            Decimal decTotalCost;
            try
            {
                decShareCost = buyStockViewModel.Shares!.Value * quote.Price;
                decTotalCost = decShareCost + Account.PURCHASE_FEE;
            }
            catch (OverflowException)
            {
                return await BuyFormWithErrorAsync(buyStockViewModel, portfolio, "This order is too large. Please enter fewer shares.");
            }

            //OD1: shares come from the funding account; the fee always comes from investment cash.
            Decimal decFundingOut = decShareCost;
            if (fundingAccount.AccountID == portfolio.AccountID)
            {
                decFundingOut += Account.PURCHASE_FEE;
            }
            if (fundingAccount.WouldOverdraw(decFundingOut))
            {
                await SendInsufficientFundsEmailAsync(portfolio.User, fundingAccount, decFundingOut,
                    "You tried to purchase " + buyStockViewModel.Shares.Value + " shares of " + stock.Ticker + ".");
                return await BuyFormWithErrorAsync(buyStockViewModel, portfolio,
                    "Insufficient funds: the funding account must cover the shares"
                    + (fundingAccount.AccountID == portfolio.AccountID ? " and the $10.00 purchase fee." : ".")
                    + " Nothing was charged.");
            }
            if (fundingAccount.AccountID != portfolio.AccountID && portfolio.WouldOverdraw(Account.PURCHASE_FEE))
            {
                await SendInsufficientFundsEmailAsync(portfolio.User, portfolio, Account.PURCHASE_FEE,
                    "Your investment cash could not cover the fee for purchasing " + stock.Ticker + ".");
                return await BuyFormWithErrorAsync(buyStockViewModel, portfolio,
                    "Insufficient funds: this investment account needs $10.00 cash for the purchase fee, even when checking or savings pays for the shares. Nothing was charged.");
            }

            //The protected review includes balances and all order inputs, preventing edits or a replay from silently creating another purchase.
            String strOrderFacts = GetBuyOrderFacts(buyStockViewModel, portfolio, fundingAccount, quote.Price);
            if (bolConfirm == false || IsCurrentBuyReview(buyStockViewModel.ReviewToken, strOrderFacts) == false)
            {
                await PopulateBuyFormAsync(buyStockViewModel, portfolio);
                buyStockViewModel.SelectedStockName = stock.StockName + " (" + stock.Ticker + ")";
                buyStockViewModel.FundingAccountText = fundingAccount.DropdownText;
                buyStockViewModel.CurrentPrice = quote.Price;
                buyStockViewModel.ShareCost = decShareCost;
                buyStockViewModel.TotalCost = decTotalCost;
                buyStockViewModel.FundingBalanceAfter = fundingAccount.Balance - decFundingOut;
                buyStockViewModel.PortfolioBalanceAfter = portfolio.Balance - Account.PURCHASE_FEE
                    - (fundingAccount.AccountID == portfolio.AccountID ? decShareCost : 0m);
                buyStockViewModel.OrderReady = true;
                buyStockViewModel.ReviewToken = _purchaseProtector.Protect(JsonSerializer.Serialize(new String[]
                {
                    DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), strOrderFacts
                }));
                if (bolConfirm)
                {
                    ViewBag.ErrorMessage = "The order, balances, or review changed or expired. Please review this summary and confirm again. Nothing was charged.";
                }
                return View("Buy", buyStockViewModel);
            }

            //P2/D21: set navigation properties so EF fills the holding's transaction foreign keys in one save.
            Transaction purchase = new Transaction();
            purchase.Account = fundingAccount;
            purchase.Amount = -decShareCost;
            purchase.TransactionDate = buyStockViewModel.TransactionDate.Value.Date;
            purchase.TransactionType = TransactionType.Withdraw;
            purchase.Description = "Stock Purchase - Account " + portfolio.AccountNumber;
            purchase.Comments = buyStockViewModel.Comments;
            purchase.ApprovalStatus = ApprovalStatus.Approved;
            purchase.IsActive = true;

            Transaction fee = new Transaction();
            fee.Account = portfolio;
            fee.Amount = -Account.PURCHASE_FEE;
            fee.TransactionDate = buyStockViewModel.TransactionDate.Value.Date;
            fee.TransactionType = TransactionType.Fee;
            fee.Description = "Fee: " + stock.StockName;
            fee.ApprovalStatus = ApprovalStatus.Approved;
            fee.IsActive = true;

            //A repeat purchase is a new lot; existing lots are never changed.
            StockHolding holding = new StockHolding();
            holding.Account = portfolio;
            holding.Stock = stock;
            holding.PurchaseTransaction = purchase;
            holding.FeeTransaction = fee;
            holding.SharesPurchased = buyStockViewModel.Shares.Value;
            holding.PurchasePrice = quote.Price;
            holding.PurchaseDate = buyStockViewModel.TransactionDate.Value.Date;

            fundingAccount.Balance -= decShareCost;
            portfolio.Balance -= Account.PURCHASE_FEE;
            _context.Transactions.Add(purchase);
            _context.Transactions.Add(fee);
            _context.StockHoldings.Add(holding);
            await _context.SaveChangesAsync();
            return RedirectToAction("Details", new { id = portfolio.AccountID, message = "Your purchase of "
                + holding.SharesPurchased + " shares of " + stock.Ticker + " was completed." });
        }

        //--PRESTON--
        //Keep inputs after an error; clear confirmation and reload all display facts and dropdowns.
        private async Task<IActionResult> BuyFormWithErrorAsync(BuyStockViewModel buyStockViewModel, Account portfolio, String strMessage)
        {
            buyStockViewModel.OrderReady = false;
            buyStockViewModel.ReviewToken = null;
            await PopulateBuyFormAsync(buyStockViewModel, portfolio);
            ViewBag.ErrorMessage = strMessage;
            return View("Buy", buyStockViewModel);
        }

        //--PRESTON--
        // NOT FROM CLASS: a protected JSON quote identifies its customer, portfolio, stock, and displayed price without trusting browser values.
        private Decimal? ReadDisplayedBuyPrice(BuyStockViewModel buyStockViewModel, Account portfolio, Int32 intStockID)
        {
            try
            {
                if (buyStockViewModel.DisplayedQuotes.ContainsKey(intStockID) == false) return null;
                String[]? fields = JsonSerializer.Deserialize<String[]>(
                    _purchaseProtector.Unprotect(buyStockViewModel.DisplayedQuotes[intStockID]));
                Decimal decPrice;
                if (fields == null || fields.Length != 4 || fields[0] != portfolio.UserID
                    || fields[1] != portfolio.AccountID.ToString(CultureInfo.InvariantCulture)
                    || fields[2] != intStockID.ToString(CultureInfo.InvariantCulture)
                    || Decimal.TryParse(fields[3], NumberStyles.Number, CultureInfo.InvariantCulture, out decPrice) == false)
                {
                    return null;
                }
                return decPrice;
            }
            catch (Exception)
            {
                return null;
            }
        }

        //--PRESTON--
        //The reviewed facts cover every customer input, the current price, and both balances.
        private String GetBuyOrderFacts(BuyStockViewModel buyStockViewModel, Account portfolio, Account fundingAccount, Decimal decPrice)
        {
            return JsonSerializer.Serialize(new String[]
            {
                portfolio.UserID, portfolio.AccountID.ToString(CultureInfo.InvariantCulture),
                buyStockViewModel.StockID!.Value.ToString(CultureInfo.InvariantCulture),
                buyStockViewModel.Shares!.Value.ToString(CultureInfo.InvariantCulture),
                fundingAccount.AccountID.ToString(CultureInfo.InvariantCulture),
                buyStockViewModel.TransactionDate!.Value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                buyStockViewModel.Comments ?? "", decPrice.ToString(CultureInfo.InvariantCulture),
                fundingAccount.Balance.ToString(CultureInfo.InvariantCulture), portfolio.Balance.ToString(CultureInfo.InvariantCulture)
            });
        }

        //--PRESTON--
        // NOT FROM CLASS: authenticated review facts expire after ten minutes and must match the recalculated order before saving.
        private Boolean IsCurrentBuyReview(String? strToken, String strOrderFacts)
        {
            try
            {
                if (String.IsNullOrWhiteSpace(strToken)) return false;
                String[]? fields = JsonSerializer.Deserialize<String[]>(_purchaseProtector.Unprotect(strToken));
                DateTime datIssued;
                return fields != null && fields.Length == 2 && fields[1] == strOrderFacts
                    && DateTime.TryParse(fields[0], CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out datIssued)
                    && datIssued <= DateTime.UtcNow && datIssued >= DateTime.UtcNow.AddMinutes(-10);
            }
            catch (Exception)
            {
                return false;
            }
        }

        //--PRESTON--
        //D2/D15: the existing H0 service adds the team prefix and handles delivery failures.
        private async Task SendInsufficientFundsEmailAsync(AppUser user, Account account, Decimal decAttempted, String strWhatHappened)
        {
            String strBody = "Hello " + user.FirstName + "," + Environment.NewLine + strWhatHappened
                + Environment.NewLine + "Account: " + account.AccountName + " (" + account.MaskedNumber + ")"
                + Environment.NewLine + "Amount attempted: " + decAttempted.ToString("C")
                + Environment.NewLine + "Available balance: " + account.Balance.ToString("C")
                + Environment.NewLine + "No money was moved and no fees were charged.";
            await _emailService.SendEmailAsync(user.Email!, "Insufficient funds", strBody);
        }

        //--PRESTON--
        //P2: display values are loaded from the database and price service, never accepted as posted facts.
        private async Task PopulateBuyFormAsync(BuyStockViewModel buyStockViewModel, Account portfolio)
        {
            buyStockViewModel.PortfolioName = portfolio.AccountName;
            buyStockViewModel.PortfolioNumber = portfolio.MaskedNumber;
            buyStockViewModel.PortfolioCashBalance = portfolio.Balance;
            buyStockViewModel.Stocks = await _context.Stocks.Include(s => s.StockType)
                .OrderBy(s => s.StockName).ThenBy(s => s.StockID).ToListAsync();
            buyStockViewModel.Quotes = new Dictionary<Int32, StockQuote>();
            buyStockViewModel.DisplayedQuotes = new Dictionary<Int32, String>();

            List<Task<StockQuote?>> quoteRequests = new List<Task<StockQuote?>>();
            foreach (Stock stock in buyStockViewModel.Stocks)
            {
                quoteRequests.Add(GetTradeQuoteAsync(stock.Ticker));
            }

            // NOT FROM CLASS: Task.WhenAll overlaps quote requests so 21 slow prices don't make the customer wait through 21 separate timeouts.
            StockQuote?[] quotes = await Task.WhenAll(quoteRequests);
            for (Int32 intIndex = 0; intIndex < quotes.Length; intIndex++)
            {
                StockQuote? quote = quotes[intIndex];
                if (quote != null && quote.Price > 0)
                {
                    buyStockViewModel.Quotes[buyStockViewModel.Stocks[intIndex].StockID] = quote;
                    buyStockViewModel.DisplayedQuotes[buyStockViewModel.Stocks[intIndex].StockID] = _purchaseProtector.Protect(
                        JsonSerializer.Serialize(new String[] { portfolio.UserID, portfolio.AccountID.ToString(CultureInfo.InvariantCulture),
                            buyStockViewModel.Stocks[intIndex].StockID.ToString(CultureInfo.InvariantCulture), quote.Price.ToString(CultureInfo.InvariantCulture) }));
                }
            }

            //HW4/HW5 SelectList pattern: rebuild this list whenever the form is shown.
            ViewBag.FundingAccounts = await GetBuyFundingAccountsSelectListAsync(portfolio.User.UserName!, portfolio.AccountID,
                buyStockViewModel.FundingAccountID);
        }

        //--PRESTON--
        //D8: one failed quote must not stop the securities list or substitute a zero price.
        private async Task<StockQuote?> GetTradeQuoteAsync(String strTicker)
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

        //--PRESTON--
        //P2: funding is one active checking/savings account or this portfolio's approved cash; never an IRA.
        private async Task<SelectList> GetBuyFundingAccountsSelectListAsync(String strUserName, Int32 intPortfolioID,
            Int32? intSelectedAccountID)
        {
            List<Account> accounts = await _context.Accounts
                .Where(a => a.User.UserName == strUserName && a.IsActive
                         && (a.AccountType == AccountType.Checking || a.AccountType == AccountType.Savings
                             || (a.AccountID == intPortfolioID && a.AccountType == AccountType.Stock
                                 && a.ApprovalStatus == ApprovalStatus.Approved)))
                .OrderBy(a => a.AccountNumber).ToListAsync();
            return new SelectList(accounts, "AccountID", "DropdownText", intSelectedAccountID);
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
                .Include(a => a.StockHoldings).ThenInclude(h => h.PurchaseTransaction).ThenInclude(t => t.Account)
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
