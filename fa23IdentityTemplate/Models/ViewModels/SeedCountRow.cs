namespace Milestone6.Models
{
    // One line of the counts panel on the Seed page
    public class SeedCountRow
    {
        public String TableName { get; set; } = String.Empty;
        public int Actual { get; set; }
        public int Expected { get; set; }
    }
}
