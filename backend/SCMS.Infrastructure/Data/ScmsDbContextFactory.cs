using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SCMS.Infrastructure.Data;

public class ScmsDbContextFactory : IDesignTimeDbContextFactory<ScmsDbContext>
{
    public ScmsDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<ScmsDbContext>();
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=scms;Username=postgres;Password=postgres";
        optionsBuilder.UseNpgsql(connectionString);
        return new ScmsDbContext(optionsBuilder.Options);
    }
}
