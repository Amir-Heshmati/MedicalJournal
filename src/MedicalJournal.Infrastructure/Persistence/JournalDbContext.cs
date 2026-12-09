using MedicalJournal.Domain.Content;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MedicalJournal.Infrastructure.Persistence;

public sealed class JournalDbContext(DbContextOptions<JournalDbContext> options)
    : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Publication> Publications => Set<Publication>();
    public DbSet<NewsChange> NewsChanges => Set<NewsChange>();
    public DbSet<AuthorProfile> AuthorProfiles => Set<AuthorProfile>();
    public DbSet<DeskSubmission> DeskSubmissions => Set<DeskSubmission>();
    public DbSet<SubmissionRound> SubmissionRounds => Set<SubmissionRound>();
    public DbSet<ContactMessage> ContactMessages => Set<ContactMessage>();
    public DbSet<Issue> Issues => Set<Issue>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        var contact = builder.Entity<ContactMessage>();
        contact.HasIndex(x => x.TrackingToken).IsUnique();
        contact.Property(x => x.ReplyText).HasMaxLength(4000);
        contact.Property(x => x.Version).IsRowVersion();
        var submission = builder.Entity<DeskSubmission>();
        submission.HasIndex(x => x.Token).IsUnique();
        submission.HasIndex(x => x.ReviewerId);
        submission.Property(x => x.ReviewerId).HasMaxLength(450);
        submission.Property(x => x.Version).IsRowVersion();
        submission.Property(x => x.RoundNumber).HasDefaultValue(1);
        var round = builder.Entity<SubmissionRound>();
        round.HasKey(x => new { x.SubmissionId, x.Number });
        round.Property(x => x.ReviewerId).HasMaxLength(450);
        round.HasOne<DeskSubmission>().WithMany().HasForeignKey(x => x.SubmissionId).OnDelete(DeleteBehavior.Restrict);
        var author = builder.Entity<AuthorProfile>();
        author.HasKey(x => x.UserId);
        author.Property(x => x.DisplayName).HasMaxLength(120);
        author.HasOne<IdentityUser>().WithOne().HasForeignKey<AuthorProfile>(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        var newsChange = builder.Entity<NewsChange>();
        newsChange.Property(x => x.Reason).HasMaxLength(600);
        newsChange.Property(x => x.EditorId).HasMaxLength(450);
        newsChange.HasOne<Publication>().WithMany().HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Restrict);
        newsChange.HasIndex(x => new { x.PublicationId, x.Kind, x.At });
        var publication = builder.Entity<Publication>();
        publication.Property(x => x.Title).HasMaxLength(180);
        publication.Property(x => x.Summary).HasMaxLength(400);
        publication.Property(x => x.AuthorId).HasMaxLength(450);
        publication.Property(x => x.PhotoContentType).HasMaxLength(32);
        publication.Property(x => x.CreditedAuthor).HasMaxLength(120);
        publication.Property(x => x.References).HasMaxLength(6000);
        publication.Property(x => x.PhotoAlt).HasMaxLength(PublicationPhoto.MaximumAltLength);
        publication.Property(x => x.ReviewNote).HasMaxLength(1000);
        publication.Property(x => x.Version).IsRowVersion();
        publication.HasIndex(x => new { x.Status, x.Kind, x.PublishedAt });
        publication.HasIndex(x => x.ScheduledAt).HasFilter("[ScheduledAt] IS NOT NULL");
        publication.HasOne<Issue>().WithMany().HasForeignKey(x => x.IssueId).OnDelete(DeleteBehavior.Restrict);
        publication.HasOne<IdentityUser>().WithMany().HasForeignKey(x => x.AuthorId).OnDelete(DeleteBehavior.Restrict);
        var issue = builder.Entity<Issue>();
        issue.HasIndex(x => x.ScheduledAt).HasFilter("[ScheduledAt] IS NOT NULL");
        issue.Property(x => x.Title).HasMaxLength(180);
        issue.Property(x => x.Version).IsRowVersion();
        issue.HasIndex(x => x.Number).IsUnique();
    }
}
