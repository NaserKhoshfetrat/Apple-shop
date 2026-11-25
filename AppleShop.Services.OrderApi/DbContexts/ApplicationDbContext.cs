using AppleShop.Services.OrderApi.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace AppleShop.Services.OrderApi.DbContexts
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions options) : base(options)
        { }

        public DbSet<OrderHeader> OrderHeaders { get; set; }
        public DbSet<OrderDetails> OrderDetails { get; set; }
    }
}
