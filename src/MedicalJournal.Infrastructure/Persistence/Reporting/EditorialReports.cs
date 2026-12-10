using MedicalJournal.Application.Publishing.Scheduling;
using MedicalJournal.Application.Reporting;
using MedicalJournal.Domain.Content;
using MedicalJournal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace MedicalJournal.Infrastructure.Persistence.Reporting;

public sealed class EditorialReports(JournalDbContext db, TimeProvider clock) : IEditorialReports
{
    public async Task<EditorialReport> OverviewAsync(CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(clock.GetLocalNow().DateTime);
        var publications = await db.Publications.GroupBy(item => new { item.Kind, item.Status })
            .Select(group => new PublicationCount(group.Key.Kind, group.Key.Status, group.Count())).ToListAsync(ct);
        var submissions = await db.DeskSubmissions.GroupBy(item => item.Status)
            .Select(group => new SubmissionCount(group.Key, group.Count())).ToListAsync(ct);
        var overdue = await db.DeskSubmissions.CountAsync(item =>
            item.Status == SubmissionStatus.Assigned && item.ReviewDueOn < today, ct);

        var issues = await db.Issues.GroupBy(_ => 1)
            .Select(group => new IssueTotals(group.Count(item => item.PublishedAt == null),
                group.Count(item => item.PublishedAt != null), group.Count(item => item.ScheduledAt != null)))
            .SingleOrDefaultAsync(ct) ?? new IssueTotals(0, 0, 0);

        var contacts = await db.ContactMessages.GroupBy(_ => 1)
            .Select(group => new ContactTotals(group.Count(item => item.ReadAt == null),
                group.Count(item => item.TrackingToken != null && item.RepliedAt == null),
                group.Count(item => item.RepliedAt != null)))
            .SingleOrDefaultAsync(ct) ?? new ContactTotals(0, 0, 0);

        var news = db.Publications.Where(item => item.Kind == PublicationKind.News && item.ScheduledAt != null)
            .Select(item => new { Kind = ScheduleKind.News, item.Id, item.Title, item.ScheduledAt });
        var scheduledNews = await news.CountAsync(ct);
        var scheduledIssues = db.Issues.Where(item => item.ScheduledAt != null)
            .Select(item => new { Kind = ScheduleKind.Issue, item.Id, item.Title, item.ScheduledAt });
        var upcoming = await news.Concat(scheduledIssues)
            .OrderBy(item => item.ScheduledAt).ThenBy(item => item.Kind).ThenBy(item => item.Id)
            .Take(8).ToListAsync(ct);
        var schedule = upcoming.Select(item => new ScheduledRelease(
            new ScheduleTarget(item.Kind, item.Id), item.Title, item.ScheduledAt!.Value)).ToList();

        return new EditorialReport(publications, submissions, overdue, issues, contacts, scheduledNews, schedule);
    }
}
