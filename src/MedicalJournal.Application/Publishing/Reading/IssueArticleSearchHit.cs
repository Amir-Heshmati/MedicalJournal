namespace MedicalJournal.Application.Publishing.Reading;

public sealed record IssueArticleSearchHit(int Id, string Title, string Summary, int IssueId, int IssueNumber);
