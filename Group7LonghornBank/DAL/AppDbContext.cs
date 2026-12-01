using System;
using Microsoft.EntityFrameworkCore;

//TODO: Update this using statement to include your project name
using Group7LonghornBank.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

//TODO: Make this namespace match your project name
namespace Group7LonghornBank.DAL
{
    //NOTE: This class definition references the user class for this project.  
    //If your User class is called something other than AppUser, you will need
    //to change it in the line below
    public class AppDbContext: IdentityDbContext<AppUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options){ }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            //this code makes sure the database is re-created on the $5/month Azure tier
            builder.HasPerformanceLevel("Basic");
            builder.HasServiceTier("Basic");
            base.OnModelCreating(builder);

            // Our tables never delete rows, and some point at the same table twice
            // (StockHolding -> Transaction, Dispute -> AppUser), which SQL Server can't cascade.
            // Restrict = the database refuses deletes that would orphan related rows.
            foreach (var foreignKey in builder.Model.GetEntityTypes()
                         .Where(e => e.ClrType.Namespace == typeof(Account).Namespace)
                         .SelectMany(e => e.GetForeignKeys()))
            {
                foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
            }
        }

        // No DbSet<AppUser>: it's inherited from IdentityDbContext as Users
        public DbSet<StockType> StockTypes { get; set; }
        public DbSet<Stock> Stocks { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<StockHolding> StockHoldings { get; set; }
        public DbSet<StockSale> StockSales { get; set; }
        public DbSet<Dispute> Disputes { get; set; }
    }
}
