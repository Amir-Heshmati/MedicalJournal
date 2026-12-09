namespace MedicalJournal.Application.Publishing;

public enum EditorialAccountRole { Author, Reviewer }

public sealed record AuthorAccount(string Id, string UserName, string? DisplayName, bool Disabled, bool IsReviewer);

public interface IAuthorAccounts
{
    Task<IReadOnlyList<AuthorAccount>> ListAsync(CancellationToken ct);
    Task<AuthorAccount?> FindAsync(string id, CancellationToken ct);
    Task CreateAsync(string userName, string displayName, string password, EditorialAccountRole role, CancellationToken ct);
    Task UpdateAsync(string id, string displayName, bool disabled, CancellationToken ct);
}
