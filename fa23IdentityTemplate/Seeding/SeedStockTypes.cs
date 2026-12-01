using Microsoft.EntityFrameworkCore;

using Milestone6.DAL;
using Milestone6.Models;

namespace Milestone6.Seeding
{
    public static class SeedStockTypes
    {
        public static async Task SeedAllStockTypes(AppDbContext context)
        {
            // Distinct StockType values from Stocks.csv, in order of first appearance
            List<String> typeNames = new List<String>()
            {
                "Ordinary",
                "ETF",
                "Futures",
                "Mutual Fund",
                "Index Fund"
            };

            String errorFlag = "Start";
            try
            {
                foreach (String typeName in typeNames)
                {
                    errorFlag = typeName;

                    // skip if this type is already in the database (no duplicates on a second click)
                    if (await context.StockTypes.AnyAsync(st => st.TypeName == typeName))
                    {
                        continue;
                    }
                    context.StockTypes.Add(new StockType() { TypeName = typeName });
                }
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                throw new Exception("There was a problem adding the stock type: " + errorFlag, ex);
            }
        }
    }
}
