using AppleShop.Services.Email.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace AppleShop.Services.Email.DbContexts
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions options) : base(options)
        { }

        public DbSet<EmailLog> EmailLogs { get; set; }
    }
}
