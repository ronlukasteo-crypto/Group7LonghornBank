using System.ComponentModel.DataAnnotations;

namespace Milestone6.Models
{
    // A table (not an enum) because admins can add new stock types
    public class StockType
    {
        public int StockTypeID { get; set; }

        [Required]
        [Display(Name = "Stock Type")]
        public String TypeName { get; set; } = String.Empty;

        public List<Stock> Stocks { get; set; } = new List<Stock>();
    }
}
