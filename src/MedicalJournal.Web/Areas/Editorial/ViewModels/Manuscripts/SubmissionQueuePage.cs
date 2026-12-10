using MedicalJournal.Application.Accounts;
using MedicalJournal.Application.Manuscripts;
using MedicalJournal.Application.Pagination;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Manuscripts;

public sealed record SubmissionQueuePage(QueuePage<SubmissionRow> Results, SubmissionFilter Filter,
    bool IsEditor, IReadOnlyList<AuthorAccount> Reviewers, DateOnly Today);
