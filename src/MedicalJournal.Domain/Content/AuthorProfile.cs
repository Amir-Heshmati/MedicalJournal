namespace MedicalJournal.Domain.Content;

public sealed class AuthorProfile
{
    private AuthorProfile() { }

    public AuthorProfile(string userId, string displayName)
    {
        UserId = userId;
        Rename(displayName);
    }

    public string UserId { get; private set; } = "";
    public string DisplayName { get; private set; } = "";

    public void Rename(string displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName) || displayName.Trim().Length > 120)
            throw new InvalidOperationException("نام نمایشی باید بین ۱ تا ۱۲۰ نویسه باشد.");

        DisplayName = displayName.Trim();
    }
}
