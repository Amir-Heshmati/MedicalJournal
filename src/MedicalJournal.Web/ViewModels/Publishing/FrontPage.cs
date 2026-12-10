using MedicalJournal.Application.Publishing.Reading;

namespace MedicalJournal.Web.ViewModels.Publishing;

public record FrontPage(IReadOnlyList<PublicationItem> News, IssueItem? LatestIssue);
