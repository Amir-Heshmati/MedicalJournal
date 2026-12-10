using MedicalJournal.Application.Accounts;
using MedicalJournal.Domain.Content;
using MedicalJournal.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MedicalJournal.Infrastructure.Persistence.Accounts;

public sealed class AuthorAccounts(JournalDbContext db, UserManager<IdentityUser> users) : IAuthorAccounts
{
    private const string AuthorRole = "Author";
    private const string ReviewerRole = "Reviewer";
    private const string EditorRole = "Editor";

    public async Task<IReadOnlyList<AuthorAccount>> ListAsync(CancellationToken ct)
        => await Query(null).ToListAsync(ct);

    public Task<AuthorAccount?> FindAsync(string id, CancellationToken ct)
        => Query(id).SingleOrDefaultAsync(ct);

    private IQueryable<AuthorAccount> Query(string? id)
        => from user in db.Users.AsNoTracking()
           where id == null || user.Id == id
           where db.UserRoles.Any(link => link.UserId == user.Id &&
               db.Roles.Any(role => role.Id == link.RoleId && (role.Name == AuthorRole || role.Name == ReviewerRole)))
           where !db.UserRoles.Any(link => link.UserId == user.Id &&
               db.Roles.Any(role => role.Id == link.RoleId && role.Name == EditorRole))
           join author in db.AuthorProfiles on user.Id equals author.UserId into profiles
           from profile in profiles.DefaultIfEmpty()
           orderby user.UserName
           select new AuthorAccount(user.Id, user.UserName!, profile.DisplayName, user.LockoutEnd == DateTimeOffset.MaxValue,
               db.UserRoles.Any(link => link.UserId == user.Id && db.Roles.Any(role => role.Id == link.RoleId && role.Name == ReviewerRole)));

    public async Task CreateAsync(string userName, string displayName, string password, EditorialAccountRole role, CancellationToken ct)
    {
        if (!Enum.IsDefined(role))
            throw new InvalidOperationException("نقش حساب معتبر نیست.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var user = new IdentityUser(userName.Trim());
        var profile = new AuthorProfile(user.Id, displayName);
        Require(await users.CreateAsync(user, password));
        Require(await users.AddToRoleAsync(user, role == EditorialAccountRole.Reviewer ? ReviewerRole : AuthorRole));
        db.AuthorProfiles.Add(profile);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    public async Task UpdateAsync(string id, string displayName, bool disabled, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var current = await FindAsync(id, ct) ?? throw new KeyNotFoundException();
        var user = await users.FindByIdAsync(id) ?? throw new KeyNotFoundException();
        var profile = await db.AuthorProfiles.FindAsync([id], ct);
        if (profile is null)
            db.AuthorProfiles.Add(new AuthorProfile(id, displayName));
        else
            profile.Rename(displayName);

        if (current.Disabled != disabled)
        {
            user.LockoutEnabled = true;
            user.LockoutEnd = disabled ? DateTimeOffset.MaxValue : null;
            user.AccessFailedCount = 0;
            Require(await users.UpdateSecurityStampAsync(user));
        }

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private static void Require(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(string.Join(" ", result.Errors.Select(error => error.Code switch
            {
                "DuplicateUserName" => "این نام کاربری قبلا ثبت شده است.",
                "InvalidUserName" => "نام کاربری معتبر نیست.",
                "PasswordTooShort" => "رمز عبور کوتاه است.",
                "PasswordRequiresDigit" => "رمز عبور باید دست‌کم یک رقم داشته باشد.",
                "PasswordRequiresLower" => "رمز عبور باید دست‌کم یک حرف کوچک لاتین داشته باشد.",
                "PasswordRequiresUpper" => "رمز عبور باید دست‌کم یک حرف بزرگ لاتین داشته باشد.",
                "PasswordRequiresNonAlphanumeric" => "رمز عبور باید دست‌کم یک نشانه مانند ! داشته باشد.",
                "PasswordRequiresUniqueChars" => "از نویسه‌های متفاوت بیشتری در رمز عبور استفاده کنید.",
                "ConcurrencyFailure" => "حساب تغییر کرده است. صفحه را دوباره باز کنید.",
                _ => "تغییر حساب انجام نشد."
            })));
    }
}
