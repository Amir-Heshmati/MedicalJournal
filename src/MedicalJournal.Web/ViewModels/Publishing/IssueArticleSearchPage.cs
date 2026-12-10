using MedicalJournal.Application.Publishing.Reading;

namespace MedicalJournal.Web.ViewModels.Publishing;

public sealed record IssueArticleSearchPage(string? Query, IReadOnlyList<IssueArticleSearchHit> Results);
