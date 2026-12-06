using MedicalJournal.Application.Publishing;
using MedicalJournal.Domain.Content;

namespace MedicalJournal.Web.ViewModels;

public sealed record NewsArchivePage(NewsPage Results, string? Query, NewsCategory? Category);
