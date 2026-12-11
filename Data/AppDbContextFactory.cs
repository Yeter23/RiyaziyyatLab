using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RiyaziyyatLab.Data
{
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();

            // Burada Program.cs-dəki connection string ilə eyni olmalıdır
            optionsBuilder.UseSqlite("Data Source=riyaziyyatlab.db");

            return new AppDbContext(optionsBuilder.Options);
        }
    }
}