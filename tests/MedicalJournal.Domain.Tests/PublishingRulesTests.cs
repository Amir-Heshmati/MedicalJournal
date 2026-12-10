using MedicalJournal.Domain.Content;
using Xunit;

namespace MedicalJournal.Domain.Tests;

public sealed class PublishingRulesTests
{
    private static readonly DateTimeOffset PublicationTime = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void DraftCannotBePublishedOrApprovedBeforeReview()
    {
        var story = new Publication("News", "Summary", "Body", PublicationKind.News, "author", null);

        Assert.Throws<InvalidOperationException>(story.Approve);
        Assert.Throws<InvalidOperationException>(() => story.Publish(PublicationTime));
        Assert.Equal(PublicationStatus.Draft, story.Status);
        Assert.Null(story.PublishedAt);

        story.Submit();
        story.Approve();
        story.SetSchedule(PublicationTime.AddMinutes(10));
        story.Publish(PublicationTime);

        Assert.Equal(PublicationStatus.Published, story.Status);
        Assert.Equal(PublicationTime, story.PublishedAt);
        Assert.Null(story.ScheduledAt);
    }

    [Fact]
    public void IssueRejectsIncompleteContentsWithoutPublishingApprovedItems()
    {
        var issue = new Issue(1, "Issue");
        var first = new Publication("First", "Summary", "Body", PublicationKind.Article, "author", issue.Id);
        var second = new Publication("Second", "Summary", "Body", PublicationKind.Article, "author", issue.Id);
        first.Submit();
        first.Approve();

        Assert.Throws<InvalidOperationException>(() => issue.Publish([], PublicationTime));
        Assert.Throws<InvalidOperationException>(() => issue.Publish([first, second], PublicationTime));
        Assert.Equal(PublicationStatus.Approved, first.Status);
        Assert.Null(issue.PublishedAt);

        second.Submit();
        second.Approve();
        issue.Publish([first, second], PublicationTime);

        Assert.Equal(PublicationTime, issue.PublishedAt);
        Assert.All(new[] { first, second }, article =>
        {
            Assert.Equal(PublicationStatus.Published, article.Status);
            Assert.Equal(issue.PublishedAt, article.PublishedAt);
        });
    }

    [Fact]
    public void AcceptanceRequiresReviewByTheAssignedReviewer()
    {
        var submission = new DeskSubmission("Writer", "writer@example.test", "Title", "Summary", "Body", null, PublicationTime);
        Assert.Throws<InvalidOperationException>(() => submission.Decide(true, "Accept", PublicationTime));
        submission.Assign("reviewer", DateOnly.FromDateTime(PublicationTime.UtcDateTime));

        Assert.Throws<InvalidOperationException>(() =>
            submission.Review("other", ReviewRecommendation.Accept, "Review", PublicationTime));
        Assert.Equal(SubmissionStatus.Assigned, submission.Status);

        submission.Review("reviewer", ReviewRecommendation.Accept, "Review", PublicationTime);
        submission.Decide(true, "Accept", PublicationTime);

        Assert.Equal(SubmissionStatus.Accepted, submission.Status);
        Assert.Equal(PublicationTime, submission.DecisionAt);
    }
}
