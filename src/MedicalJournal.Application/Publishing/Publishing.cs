using MedicalJournal.Domain.Content;

namespace MedicalJournal.Application.Publishing;

public record PublicationItem(int Id, string Title, string Summary, PublicationKind Kind, DateTimeOffset? PublishedAt, string? PhotoAlt, NewsCategory? Category);
public record PublicationDetail(PublicationItem Item, string Body, PublicCorrection? Correction, string? AuthorName, int? IssueId, string? References);
public record IssueItem(int Id, int Number, string Title, DateTimeOffset? PublishedAt, bool HasCover, bool HasPdf, DateTimeOffset? ScheduledAt = null);
public record IssueContentItem(int Id, string Title, string Summary, string? AuthorName);
public record IssueDetail(IssueItem Issue, IReadOnlyList<IssueContentItem> Contents);
public record EditorialItem(int Id, string Title, PublicationKind Kind, PublicationStatus Status, string AuthorId, string? ReviewNote, string? PhotoAlt, NewsCategory? Category, string AuthorName, DateTimeOffset? ScheduledAt);
public sealed record PublicCorrection(string Reason, DateTimeOffset At);
public sealed record NewsHistoryItem(NewsChangeKind Kind, string Reason, DateTimeOffset At, string Editor, string PreviousTitle, string PreviousSummary, string PreviousBody);
public sealed record PublishedNewsEdit(int Id, string Title, string Summary, string Body, string Version, PublicationStatus Status, IReadOnlyList<NewsHistoryItem> History);
public record DraftEdit(string Title, string Summary, string Body, PublicationKind Kind, string? PhotoAlt, NewsCategory? Category, string? References);
public record DraftChanges(string Title, string Summary, string Body, PublicationPhoto? Photo, string? PhotoAlt, bool RemovePhoto, NewsCategory? Category, string? References);
public record DraftInput(string Title, string Summary, string Body, PublicationKind Kind, int? IssueId, PublicationPhoto? Photo, NewsCategory? Category, string? References);
public sealed record NewsPage(IReadOnlyList<PublicationItem> Items, int Number, int TotalPages, int TotalItems);
public sealed record IssuePreviewItem(int Id, string Title, string Summary, PublicationStatus Status);
public sealed record IssuePreview(int Id, int Number, string Title, IReadOnlyList<IssuePreviewItem> Contents, DateTimeOffset? ScheduledAt)
{
    public bool CanPublish => Contents.Count > 0 && Contents.All(x => x.Status == PublicationStatus.Approved);
}
public enum ScheduleKind { News, Issue }
public sealed record ScheduleTarget(ScheduleKind Kind, int Id);
public sealed record PublicationSchedule(ScheduleTarget Target, string Title, DateTimeOffset? At);

public enum EditorialAction { Submit, Approve, Publish }

public interface IPublicationQueries
{
    Task<IReadOnlyList<PublicationItem>> LatestNewsAsync(int take, CancellationToken ct);
    Task<NewsPage> BrowseNewsAsync(string? search, NewsCategory? category, int page, CancellationToken ct);
    Task<IReadOnlyList<IssueArticleSearchHit>> SearchIssueArticlesAsync(string query, CancellationToken ct);
    Task<PublicationDetail?> FindAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<IssueItem>> IssuesAsync(CancellationToken ct);
    Task<IssueDetail?> IssueAsync(int id, CancellationToken ct);
}

public interface IEditorialStore
{
    Task<QueuePage<EditorialItem>> DeskAsync(string user, bool editor, DeskFilter filter, CancellationToken ct);
    Task<IReadOnlyList<QueuePerson>> DeskAuthorsAsync(CancellationToken ct);
    Task<IReadOnlyList<IssueItem>> OpenIssuesAsync(CancellationToken ct);
    Task<Publication?> PublicationAsync(int id, CancellationToken ct);
    Task<Issue?> IssueAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<Publication>> ContentsAsync(int id, CancellationToken ct);
    Task<bool> IssueNumberExistsAsync(int number, CancellationToken ct);
    void Add(Publication publication);
    void Add(Issue issue);
    void Add(NewsChange change);
    Task<IReadOnlyList<NewsHistoryItem>> NewsHistoryAsync(int id, CancellationToken ct);
    Task<IReadOnlyList<ScheduleTarget>> DueSchedulesAsync(DateTimeOffset now, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    Task InTransactionAsync(Func<Task> work, CancellationToken ct);
}

public interface IEditorialWorkflow
{
    Task<QueuePage<EditorialItem>> DeskAsync(string user, bool editor, DeskFilter filter, CancellationToken ct);
    Task<IReadOnlyList<QueuePerson>> DeskAuthorsAsync(CancellationToken ct);
    Task<IReadOnlyList<IssueItem>> OpenIssuesAsync(CancellationToken ct);
    Task<DraftEdit> DraftAsync(int id, string user, CancellationToken ct);
    Task EditDraftAsync(int id, string user, DraftChanges input, CancellationToken ct);
    Task RequestRevisionAsync(int id, string note, CancellationToken ct);
    Task SetIssueFilesAsync(int id, byte[]? cover, byte[]? pdf, CancellationToken ct);
    Task CreateDraftAsync(DraftInput input, string user, CancellationToken ct);
    Task ChangeAsync(int id, EditorialAction action, string user, bool editor, CancellationToken ct, PublicationStatus? status = null);
    Task CreateIssueAsync(int number, string title, CancellationToken ct);
    Task<PublishedNewsEdit> PublishedNewsAsync(int id, CancellationToken ct);
    Task CorrectNewsAsync(int id, string version, string title, string summary, string body, string reason, string editorId, CancellationToken ct);
    Task WithdrawNewsAsync(int id, string version, string reason, string editorId, CancellationToken ct);
    Task<IssuePreview> PreviewIssueAsync(int id, CancellationToken ct);
    Task MoveIssueArticleAsync(int id, int articleId, bool earlier, CancellationToken ct);
    Task PublishIssueAsync(int id, CancellationToken ct);
    Task<PublicationSchedule> ScheduleAsync(ScheduleTarget target, CancellationToken ct);
    Task SetScheduleAsync(ScheduleTarget target, DateTimeOffset? at, CancellationToken ct);
    Task<IReadOnlyList<ScheduleTarget>> DueSchedulesAsync(CancellationToken ct);
    Task PublishDueAsync(ScheduleTarget target, CancellationToken ct);
}

public sealed class EditorialWorkflow(IEditorialStore store, TimeProvider clock) : IEditorialWorkflow
{
    public Task<QueuePage<EditorialItem>> DeskAsync(string user, bool editor, DeskFilter filter, CancellationToken ct)
        => store.DeskAsync(user, editor, filter, ct);

    public Task<IReadOnlyList<QueuePerson>> DeskAuthorsAsync(CancellationToken ct) => store.DeskAuthorsAsync(ct);

    public Task<IReadOnlyList<IssueItem>> OpenIssuesAsync(CancellationToken ct) => store.OpenIssuesAsync(ct);

    public async Task<DraftEdit> DraftAsync(int id, string user, CancellationToken ct)
    {
        var item = await EditableAsync(id, user, ct);
        return new DraftEdit(item.Title, item.Summary, item.Body, item.Kind, item.PhotoAlt, item.Category, item.References);
    }

    public async Task EditDraftAsync(int id, string user, DraftChanges input, CancellationToken ct)
    {
        var item = await EditableAsync(id, user, ct);
        if (input.Photo is not null || input.PhotoAlt is not null || item.PhotoAlt is not null || input.RemovePhoto)
            item.EditPhoto(input.Photo, input.PhotoAlt ?? item.PhotoAlt, input.RemovePhoto);

        if (item.Kind == PublicationKind.News || input.Category is not null)
            item.Categorize(input.Category);

        item.SetReferences(input.References);
        item.Edit(input.Title, input.Summary, input.Body);
        await store.SaveAsync(ct);
    }

    public async Task RequestRevisionAsync(int id, string note, CancellationToken ct)
    {
        var item = await store.PublicationAsync(id, ct) ?? throw new KeyNotFoundException();
        item.RequestRevision(note);
        await store.SaveAsync(ct);
    }

    public async Task SetIssueFilesAsync(int id, byte[]? cover, byte[]? pdf, CancellationToken ct)
    {
        var issue = await store.IssueAsync(id, ct) ?? throw new KeyNotFoundException();
        issue.SetFiles(cover, pdf);
        await store.SaveAsync(ct);
    }

    private async Task<Publication> EditableAsync(int id, string user, CancellationToken ct)
    {
        var item = await store.PublicationAsync(id, ct) ?? throw new KeyNotFoundException();
        if (item.AuthorId != user || item.Status != PublicationStatus.Draft)
            throw new UnauthorizedAccessException();

        return item;
    }

    public Task CreateDraftAsync(DraftInput input, string user, CancellationToken ct)
        => store.InTransactionAsync(async () =>
        {
            if (input.IssueId is int issueId)
            {
                var issue = await store.IssueAsync(issueId, ct);
                if (issue is null || issue.PublishedAt.HasValue || issue.ScheduledAt.HasValue)
                    throw new InvalidOperationException("شماره باز را انتخاب کنید.");
            }

            var draft = new Publication(input.Title, input.Summary, input.Body, input.Kind, user, input.IssueId);
            if (input.Photo is not null)
                draft.EditPhoto(input.Photo, null, false);

            if (input.Category is not null)
                draft.Categorize(input.Category);

            draft.SetReferences(input.References);
            store.Add(draft);
            await store.SaveAsync(ct);
        }, ct);

    public async Task ChangeAsync(int id, EditorialAction action, string user, bool editor, CancellationToken ct, PublicationStatus? status = null)
    {
        var item = await store.PublicationAsync(id, ct) ?? throw new KeyNotFoundException();
        switch (action)
        {
            case EditorialAction.Submit when item.AuthorId == user:
                item.Submit();
                break;
            case EditorialAction.Approve when editor:
                item.Approve();
                break;
            case EditorialAction.Publish when editor && item.Kind == PublicationKind.News:
                item.Publish(clock.GetUtcNow());
                break;
            default:
                throw new UnauthorizedAccessException();
        }

        await store.SaveAsync(ct);
    }

    public Task CreateIssueAsync(int number, string title, CancellationToken ct)
        => store.InTransactionAsync(async () =>
        {
            if (await store.IssueNumberExistsAsync(number, ct))
                throw new InvalidOperationException("این شماره قبلا ثبت شده است.");

            store.Add(new Issue(number, title));
            await store.SaveAsync(ct);
        }, ct);

    public async Task<PublishedNewsEdit> PublishedNewsAsync(int id, CancellationToken ct)
    {
        var item = await store.PublicationAsync(id, ct) ?? throw new KeyNotFoundException();
        if (item.Kind != PublicationKind.News || item.Status is not (PublicationStatus.Published or PublicationStatus.Withdrawn))
            throw new KeyNotFoundException();

        return new PublishedNewsEdit(item.Id, item.Title, item.Summary, item.Body,
            Convert.ToBase64String(item.Version), item.Status, await store.NewsHistoryAsync(id, ct));
    }

    public async Task CorrectNewsAsync(int id, string version, string title, string summary, string body, string reason, string editorId, CancellationToken ct)
    {
        var item = await LoadForChangeAsync(id, version, ct);
        store.Add(item.Correct(title, summary, body, reason, editorId, clock.GetUtcNow()));
        await store.SaveAsync(ct);
    }

    public async Task WithdrawNewsAsync(int id, string version, string reason, string editorId, CancellationToken ct)
    {
        var item = await LoadForChangeAsync(id, version, ct);
        store.Add(item.Withdraw(reason, editorId, clock.GetUtcNow()));
        await store.SaveAsync(ct);
    }

    private async Task<Publication> LoadForChangeAsync(int id, string version, CancellationToken ct)
    {
        var item = await store.PublicationAsync(id, ct) ?? throw new KeyNotFoundException();
        item.EnsurePublishedNews();
        if (version != Convert.ToBase64String(item.Version))
            throw new InvalidOperationException("خبر تغییر کرده است. صفحه را دوباره باز کنید.");
        return item;
    }

    public async Task<IssuePreview> PreviewIssueAsync(int id, CancellationToken ct)
    {
        var issue = await store.IssueAsync(id, ct) ?? throw new KeyNotFoundException();
        if (issue.PublishedAt.HasValue)
            throw new KeyNotFoundException();

        var contents = await store.ContentsAsync(id, ct);
        return new IssuePreview(issue.Id, issue.Number, issue.Title, contents
            .Select(x => new IssuePreviewItem(x.Id, x.Title, x.Summary, x.Status)).ToList(), issue.ScheduledAt);
    }

    public Task MoveIssueArticleAsync(int id, int articleId, bool earlier, CancellationToken ct)
        => store.InTransactionAsync(async () =>
        {
            var issue = await store.IssueAsync(id, ct) ?? throw new KeyNotFoundException();
            issue.MoveArticle(await store.ContentsAsync(id, ct), articleId, earlier);
            await store.SaveAsync(ct);
        }, ct);

    public Task PublishIssueAsync(int id, CancellationToken ct)
        => store.InTransactionAsync(async () =>
        {
            var issue = await store.IssueAsync(id, ct) ?? throw new KeyNotFoundException();
            issue.Publish(await store.ContentsAsync(id, ct), clock.GetUtcNow());
            await store.SaveAsync(ct);
        }, ct);

    public async Task<PublicationSchedule> ScheduleAsync(ScheduleTarget target, CancellationToken ct)
    {
        if (target.Kind == ScheduleKind.Issue)
        {
            var issue = await PreviewIssueAsync(target.Id, ct);
            if (!issue.CanPublish)
                throw new InvalidOperationException("ابتدا همه مطالب شماره را تایید کنید.");

            return new PublicationSchedule(target, issue.Title, issue.ScheduledAt);
        }

        var news = await ApprovedNewsAsync(target.Id, ct);
        return new PublicationSchedule(target, news.Title, news.ScheduledAt);
    }

    public Task SetScheduleAsync(ScheduleTarget target, DateTimeOffset? at, CancellationToken ct)
        => store.InTransactionAsync(async () =>
        {
            if (at is { } time && time <= clock.GetUtcNow())
                throw new InvalidOperationException("زمان انتشار باید در آینده باشد.");

            if (target.Kind == ScheduleKind.Issue)
            {
                var issue = await store.IssueAsync(target.Id, ct) ?? throw new KeyNotFoundException();
                var contents = at.HasValue ? await store.ContentsAsync(target.Id, ct) : [];
                issue.SetSchedule(at, contents);
            }
            else
            {
                var news = await ApprovedNewsAsync(target.Id, ct);
                news.SetSchedule(at);
            }

            await store.SaveAsync(ct);
        }, ct);

    public Task<IReadOnlyList<ScheduleTarget>> DueSchedulesAsync(CancellationToken ct)
        => store.DueSchedulesAsync(clock.GetUtcNow(), ct);

    public Task PublishDueAsync(ScheduleTarget target, CancellationToken ct)
        => store.InTransactionAsync(async () =>
        {
            var now = clock.GetUtcNow();
            if (target.Kind == ScheduleKind.Issue)
            {
                var issue = await store.IssueAsync(target.Id, ct);
                if (issue?.ScheduledAt is not { } at || at > now)
                    return;

                issue.Publish(await store.ContentsAsync(target.Id, ct), now);
            }
            else
            {
                var news = await store.PublicationAsync(target.Id, ct);
                if (news?.ScheduledAt is not { } at || at > now)
                    return;

                news.Publish(now);
            }

            await store.SaveAsync(ct);
        }, ct);

    private async Task<Publication> ApprovedNewsAsync(int id, CancellationToken ct)
    {
        var item = await store.PublicationAsync(id, ct) ?? throw new KeyNotFoundException();
        if (item.Kind != PublicationKind.News || item.Status != PublicationStatus.Approved)
            throw new InvalidOperationException("فقط خبر تاییدشده قابل زمان‌بندی است.");

        return item;
    }
}
