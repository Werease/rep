using Anybyte.Models;
using Anybyte.Serialization;
using Anybyte.Servises;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Data;
public class AppDb : DbContext
{
    public AppDb(DbContextOptions<AppDb> options) : base(options) { }
    protected AppDb(DbContextOptions options) : base(options) { }
    public DbSet<User> Users => Set<User>();
    public DbSet<AccountSecurity> AccountSecurity => Set<AccountSecurity>();
    public DbSet<EmailChallenge> EmailChallenges => Set<EmailChallenge>();
    public DbSet<UserBan> UserBans => Set<UserBan>();
    public DbSet<Project> Projects => Set<Project>();
    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Conversation> Conversations => Set<Conversation>();
    public DbSet<Message> Messages => Set<Message>();
    public DbSet<Block> Blocks => Set<Block>();
    public DbSet<Report> Reports => Set<Report>();
    public DbSet<AuditRun> Audits => Set<AuditRun>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<OutboxEvent> Outbox => Set<OutboxEvent>();
    public DbSet<AdminLog> AdminLogs => Set<AdminLog>();
    public DbSet<Media> Media => Set<Media>();
    public DbSet<ProjectTag> ProjectTags => Set<ProjectTag>();
    public DbSet<FileDeletion> FileDeletions => Set<FileDeletion>();
    public DbSet<ProjectView> ProjectViews => Set<ProjectView>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDb).Assembly);
        modelBuilder.Entity<User>().HasIndex(x => x.AvatarMediaId);
        modelBuilder.Entity<User>().HasOne<Media>().WithMany().HasForeignKey(x => x.AvatarMediaId).OnDelete(DeleteBehavior.SetNull);
        modelBuilder.HasDbFunction(typeof(SearchTypoMatcher).GetMethod(nameof(SearchTypoMatcher.Matches))!)
            .HasName("anybyte_typo_match");
        modelBuilder.Entity<ProjectTag>().HasKey(x => new { x.ProjectId, x.Kind, x.Value });
        modelBuilder.Entity<ProjectView>().HasKey(x => new { x.ProjectId, x.ViewerHash });
        modelBuilder.Entity<ProjectView>().HasIndex(x => x.SeenAt);
        modelBuilder.Entity<ProjectView>().HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<ProjectTag>().HasIndex(x => new { x.Kind, x.Value, x.ProjectId });
        modelBuilder.Entity<ProjectTag>().HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<AuditRun>().HasIndex(x => x.ProjectId).IsUnique()
            .HasFilter("\"Status\" IN ('queued', 'running')");
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var projects = ChangeTracker.Entries<Project>()
            .Where(x => x.State is EntityState.Added or EntityState.Modified).ToList();
        foreach (var entry in projects)
        {
            var project = entry.Entity;
            project.Version = Guid.NewGuid();
            project.SearchText = (project.Title + " " + project.Tagline + " " + project.Description).ToLowerInvariant();
            SearchNormalizer.Update(project);
            if (entry.State != EntityState.Added && !entry.Property(x => x.StackJson).IsModified && !entry.Property(x => x.LanguagesJson).IsModified)
                continue;
            if (entry.State != EntityState.Added)
                ProjectTags.RemoveRange(await ProjectTags.Where(x => x.ProjectId == project.Id).ToListAsync(cancellationToken));
            // Reuse tracked rows so EF does not track two instances with the same composite key.
            var tags = DataJson.Decode(project.StackJson, Array.Empty<string>()).Select(x => (Kind: "stack", Value: x))
                .Concat(DataJson.Decode(project.LanguagesJson, new Dictionary<string, decimal>()).Keys.Select(x => (Kind: "language", Value: x)))
                .Select(x => (x.Kind, Value: x.Value.Trim().ToLowerInvariant())).Where(x => x.Value.Length > 0).Distinct();
            foreach (var tag in tags)
            {
                var tracked = ProjectTags.Local.FirstOrDefault(x => x.ProjectId == project.Id && x.Kind == tag.Kind && x.Value == tag.Value)
                    ?? ChangeTracker.Entries<ProjectTag>().Select(x => x.Entity).FirstOrDefault(x => x.ProjectId == project.Id && x.Kind == tag.Kind && x.Value == tag.Value);
                if (tracked != null) Entry(tracked).State = EntityState.Unchanged;
                else ProjectTags.Add(new() { ProjectId = project.Id, Kind = tag.Kind, Value = tag.Value });
            }
        }
        return await base.SaveChangesAsync(cancellationToken);
    }

    public void Notify(
        Guid userId,
        string text,
        string link = "/dashboard")
    {
        Notifications.Add(new() { UserId = userId, Text = text, Link = link });
        Ping(userId);
    }

    public void Ping(Guid userId) => Outbox.Add(new() { UserId = userId });
}
