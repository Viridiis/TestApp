using Microsoft.EntityFrameworkCore;
using TestApp.Models;

namespace TestApp.Models
{
    public class AppDbContext : DbContext
    {
        // Odwzorowanie tabeli users
        public DbSet<User> Users { get; set; } = default!;

        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        // Metoda konfiguracyjna używana przez Entity Framework Core
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Wymagane, aby jawnie użyć domyślnego schematu 'public' w PostgreSQL
            modelBuilder.HasDefaultSchema("public");

            base.OnModelCreating(modelBuilder);
        }

    }
}
