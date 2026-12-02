//Name: Preston Tu
//Date: 12/02/2026
//Description: Gets live stock prices from the Finnhub web API (Longhorn Bank, Team 7)

using System.Text.Json;

namespace Group7LonghornBank.Services
{
    //--PRESTON--
    //Shaped like GeminiService: HttpClient + IConfiguration, async, JSON read into a small class.
    //The key comes from user-secrets / Azure configuration as StockApi:ApiKey, never from code.
    public class StockPriceService : IStockPriceService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _config;

        //Spec: quotes are reused for up to 2 minutes to avoid rate limits on pages that list every stock
        private static readonly Dictionary<String, StockQuote> _cache = new Dictionary<String, StockQuote>();
        private static readonly Object _cacheLock = new Object();
        private const Int32 CACHE_MINUTES = 2;

        public StockPriceService(HttpClient httpClient, IConfiguration config)
        {
            _httpClient = httpClient;
            _config = config;
        }

        //D8: never throws; any failure (bad key, timeout, rate limit, missing or zero price) returns null
        public async Task<StockQuote?> GetQuoteAsync(String strTicker)
        {
            try
            {
                if (String.IsNullOrWhiteSpace(strTicker))
                {
                    return null;
                }
                String strKey = strTicker.Trim().ToUpper();

                //reuse a recent quote if we have one
                lock (_cacheLock)
                {
                    if (_cache.ContainsKey(strKey) && _cache[strKey].RetrievedAt > DateTime.Now.AddMinutes(-CACHE_MINUTES))
                    {
                        return _cache[strKey];
                    }
                }

                String strApiKey = _config["StockApi:ApiKey"] ?? "";
                if (String.IsNullOrWhiteSpace(strApiKey))
                {
                    return null;
                }

                //Finnhub quote endpoint; the key travels in a header so it never shows up in a URL
                String strUrl = "https://finnhub.io/api/v1/quote?symbol=" + Uri.EscapeDataString(strKey);
                using (HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, strUrl))
                {
                    request.Headers.Add("X-Finnhub-Token", strApiKey);

                    //short timeout so a slow provider can't hang the page
                    using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(8)))
                    {
                        HttpResponseMessage response = await _httpClient.SendAsync(request, cts.Token);
                        if (response.IsSuccessStatusCode == false)
                        {
                            return null;
                        }

                        String strJson = await response.Content.ReadAsStringAsync();

                        //"c" is the current price; Finnhub returns 0 for symbols it doesn't know
                        using (JsonDocument doc = JsonDocument.Parse(strJson))
                        {
                            if (doc.RootElement.TryGetProperty("c", out JsonElement price) == false ||
                                price.ValueKind != JsonValueKind.Number)
                            {
                                return null;
                            }

                            Decimal decPrice = Math.Round(price.GetDecimal(), 2);
                            if (decPrice <= 0)
                            {
                                return null;
                            }

                            StockQuote quote = new StockQuote();
                            quote.Ticker = strKey;
                            quote.Price = decPrice;
                            quote.RetrievedAt = DateTime.Now;
                            quote.Source = "Finnhub";

                            lock (_cacheLock)
                            {
                                _cache[strKey] = quote;
                            }
                            return quote;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                //technical details are for the developer only
                Console.WriteLine("Stock price error for " + strTicker + ": " + ex.Message);
                return null;
            }
        }
    }
}
