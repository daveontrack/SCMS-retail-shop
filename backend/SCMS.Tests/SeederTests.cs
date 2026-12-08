using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SCMS.Infrastructure.Data;
using SCMS.Infrastructure.Security;
using SCMS.Infrastructure.Services;
using SCMS.Application.Interfaces;

namespace SCMS.Tests;

public class SeederTests
{
    private static ScmsDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ScmsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ScmsDbContext(options);
    }

    private static IServiceProvider BuildProvider(ScmsDbContext db)
    {
        var services = new ServiceCollection();
        services.AddSingleton(db);
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Seed_WithoutPassword_Throws()
    {
        var prev = Environment.GetEnvironmentVariable("SCMS_SEED_PASSWORD");
        Environment.SetEnvironmentVariable("SCMS_SEED_PASSWORD", null);
        try
        {
            using var db = CreateDb();
            var provider = BuildProvider(db);
            await Assert.ThrowsAsync<InvalidOperationException>(() => DevelopmentDataSeeder.SeedAsync(provider));
        }
        finally
        {
            Environment.SetEnvironmentVariable("SCMS_SEED_PASSWORD", prev);
        }
    }
}
