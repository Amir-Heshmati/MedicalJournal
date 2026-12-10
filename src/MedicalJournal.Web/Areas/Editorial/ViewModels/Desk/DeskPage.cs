using MedicalJournal.Application.Accounts;
using MedicalJournal.Application.Pagination;
using MedicalJournal.Application.Publishing.Editorial;
using MedicalJournal.Application.Publishing.Reading;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Desk;

public sealed record DeskPage(QueuePage<EditorialItem> Results, IReadOnlyList<IssueItem> Issues,
    string UserId, bool IsEditor, DeskFilter Filter, IReadOnlyList<QueuePerson> Authors);
