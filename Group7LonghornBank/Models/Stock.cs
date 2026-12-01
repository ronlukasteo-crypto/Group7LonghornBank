using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Group7LonghornBank.Models
{
    // Ticker must be unique. No price column: prices come from a web service later.
    [Index(nameof(Ticker), IsUnique = true)]
    public class Stock
    {
        public int StockID { get; set; }

        public int StockTypeID { get; set; }
        public StockType StockType { get; set; } = null!;

        [Required]
        public String Ticker { get; set; } = String.Empty;

        [Required]
        [Display(Name = "Name")]
        public String StockName { get; set; } = String.Empty;

        public List<StockHolding> StockHoldings { get; set; } = new List<StockHolding>();
    }
}
