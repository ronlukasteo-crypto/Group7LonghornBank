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
        public PortfolioController(AppDbContext context, IStockPriceService stockPriceService,
            IEmailService emailService, IDataProtectionProvider dataProtectionProvider)
        {
            _context = context;
            _stockPriceService = stockPriceService;
            _emailService = emailService;
            // NOT FROM CLASS: Data Protection authenticates quote and review tokens so a hidden field cannot change an order's price or reviewed details.
            _purchaseProtector = dataProtectionProvider.CreateProtector("Group7LonghornBank.P2.Buy.v1");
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
            StockQuote? quote = await GetBuyQuoteAsync(stock.Ticker);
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
            fee.Description = "Fee: " + stock.Ticker;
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
                quoteRequests.Add(GetBuyQuoteAsync(stock.Ticker));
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
        private async Task<StockQuote?> GetBuyQuoteAsync(String strTicker)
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
