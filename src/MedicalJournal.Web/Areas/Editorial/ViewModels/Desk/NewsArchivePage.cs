using MedicalJournal.Application.Pagination;
using MedicalJournal.Application.Publishing.Editorial;

namespace MedicalJournal.Web.Areas.Editorial.ViewModels.Desk;

public sealed record NewsArchivePage(QueuePage<EditorialItem> Results, DeskFilter Filter);