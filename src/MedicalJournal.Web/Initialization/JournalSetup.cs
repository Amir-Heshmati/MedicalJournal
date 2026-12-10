using MedicalJournal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MedicalJournal.Web.Initialization;

public static class JournalSetup
{
    public static async Task InitializeAsync(IServiceProvider services, IConfiguration config)
    {
        await using var scope = services.CreateAsyncScope();
        var provider = scope.ServiceProvider;
        await provider.GetRequiredService<JournalDbContext>().Database.MigrateAsync();
        var roles = provider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = provider.GetRequiredService<UserManager<IdentityUser>>();
        foreach (var role in new[] { "Author", "Editor", "Reviewer" })
        {
            if (!await roles.RoleExistsAsync(role))
                Require(await roles.CreateAsync(new IdentityRole(role)));

            var name = config[$"Setup:{role}:User"];
            var password = config[$"Setup:{role}:Password"];
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(password))
                continue;

            var user = await users.FindByNameAsync(name);
            if (user is null)
            {
                user = new IdentityUser(name);
                Require(await users.CreateAsync(user, password));
            }
            else if (!await users.CheckPasswordAsync(user, password))
            {
                throw new InvalidOperationException($"Account '{name}' already exists with different credentials.");
            }

            if (!await users.IsInRoleAsync(user, role))
                Require(await users.AddToRoleAsync(user, role));
        }
    }

    private static void Require(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(x => x.Description)));
    }
}
