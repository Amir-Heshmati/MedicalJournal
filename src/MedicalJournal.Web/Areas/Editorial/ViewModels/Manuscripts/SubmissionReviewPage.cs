using MedicalJournal.Application.Accounts;
using MedicalJournal.Application.Manuscripts;
using MedicalJournal.Application.Publishing.Reading;
using MedicalJournal.Domain.Content;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Manuscripts;

public sealed record SubmissionReviewPage(DeskSubmission Submission, bool IsEditor,
    IReadOnlyList<AuthorAccount> Authors, IReadOnlyList<IssueItem> Issues, IReadOnlyList<SubmissionRoundHistory> History, DateOnly Today);
