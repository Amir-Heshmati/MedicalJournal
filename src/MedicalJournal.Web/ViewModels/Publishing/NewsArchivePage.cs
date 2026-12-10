using MedicalJournal.Application.Publishing.Reading;
using MedicalJournal.Domain.Content;

namespace MedicalJournal.Web.ViewModels.Publishing;

public sealed record NewsArchivePage(NewsPage Results, string? Query, NewsCategory? Category);
