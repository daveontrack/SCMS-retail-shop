using Microsoft.EntityFrameworkCore;
using SCMS.Application.Interfaces;
using SCMS.Core.Entities;
using SCMS.Infrastructure.Data;

namespace SCMS.Infrastructure.Services;

public class RoleInitializer : IRoleInitializer
{
    private readonly ScmsDbContext _dbContext;

    public RoleInitializer(ScmsDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        var requiredRoles = new[]
        {
            ("Administrator", "Full system access."),
            ("Manager", "Management and reporting access."),
            ("Cashier", "Sales and customer access."),
            ("Inventory Staff", "Inventory, products, suppliers, and purchase access.")
        };

        var existingNames = await _dbContext.Roles
            .Select(x => x.RoleName)
            .ToListAsync(cancellationToken);

        foreach (var (name, description) in requiredRoles)
        {
            if (!existingNames.Contains(name))
            {
                _dbContext.Roles.Add(new Role
                {
                    RoleName = name,
                    Description = description
                });
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
