using System;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using SCMS.Application.DTOs;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Infrastructure.Data;
using SCMS.Infrastructure.Security;
using SCMS.Infrastructure.Services;

namespace SCMS.Tests;

public class AuthTests
{
    private static ScmsDbContext CreateDb()
    {
        var options = new DbContextOptionsBuilder<ScmsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        return new ScmsDbContext(options);
    }

    private static IConfiguration BuildConfig()
    {
        return new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:SecretKey"] = "test-secret-key-at-least-32-chars-long!!",
                ["Jwt:Issuer"] = "SCMS",
                ["Jwt:Audience"] = "SCMS",
                ["Jwt:ExpirationMinutes"] = "60",
            })
            .Build();
    }

    private static async Task<User> SeedUserAsync(ScmsDbContext db, IPasswordHasher hasher, string username, string password, bool active, string role = "Administrator")
    {
        var roleEntity = new Role { RoleId = Guid.NewGuid(), RoleName = role };
        db.Roles.Add(roleEntity);
        var user = new User
        {
            UserId = Guid.NewGuid(),
            RoleId = roleEntity.RoleId,
            Role = roleEntity,
            Username = username,
            PasswordHash = hasher.HashPassword(password),
            FullName = username,
            IsActive = active,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        db.Users.Add(user);
        await db.SaveChangesAsync();
        return user;
    }

    [Fact]
    public async Task Login_ValidCredentials_ReturnsTokenWithRole()
    {
        using var db = CreateDb();
        var hasher = new PasswordHasher();
        var user = await SeedUserAsync(db, hasher, "admin", "Password123!", true);
        var auth = new AuthService(db, hasher, BuildConfig());

        var resp = await auth.LoginAsync(new LoginRequest { Username = "admin", Password = "Password123!" });

        Assert.NotNull(resp);
        Assert.False(string.IsNullOrWhiteSpace(resp!.AccessToken));
        Assert.Equal("Administrator", resp.User.RoleName);

        // Decode token and verify role claim
        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var token = handler.ReadJwtToken(resp.AccessToken);
        Assert.Contains(token.Claims, c => c.Type == System.Security.Claims.ClaimTypes.Role && c.Value == "Administrator");
    }

    [Fact]
    public async Task Login_InvalidPassword_ReturnsNull()
    {
        using var db = CreateDb();
        var hasher = new PasswordHasher();
        await SeedUserAsync(db, hasher, "admin", "Password123!", true);
        var auth = new AuthService(db, hasher, BuildConfig());

        var resp = await auth.LoginAsync(new LoginRequest { Username = "admin", Password = "wrong" });
        Assert.Null(resp);
    }

    [Fact]
    public async Task Login_UnknownUser_ReturnsNull()
    {
        using var db = CreateDb();
        var hasher = new PasswordHasher();
        var auth = new AuthService(db, hasher, BuildConfig());

        var resp = await auth.LoginAsync(new LoginRequest { Username = "nobody", Password = "Password123!" });
        Assert.Null(resp);
    }

    [Fact]
    public async Task Login_InactiveUser_ReturnsNull()
    {
        using var db = CreateDb();
        var hasher = new PasswordHasher();
        await SeedUserAsync(db, hasher, "admin", "Password123!", false);
        var auth = new AuthService(db, hasher, BuildConfig());

        var resp = await auth.LoginAsync(new LoginRequest { Username = "admin", Password = "Password123!" });
        Assert.Null(resp);
    }
}
