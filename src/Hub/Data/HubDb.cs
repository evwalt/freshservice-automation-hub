using Microsoft.EntityFrameworkCore;

namespace Hub;

public sealed class HubDb(DbContextOptions<HubDb> options) : DbContext(options)
{
    public DbSet<TicketEntity> Tickets => Set<TicketEntity>();
    public DbSet<ChangeEntity> Changes => Set<ChangeEntity>();
    public DbSet<AssetEntity> Assets => Set<AssetEntity>();
    public DbSet<AgentEntity> Agents => Set<AgentEntity>();
    public DbSet<GroupEntity> Groups => Set<GroupEntity>();
    public DbSet<AgentGroupMembership> AgentGroupMemberships => Set<AgentGroupMembership>();
    public DbSet<RequesterEntity> Requesters => Set<RequesterEntity>();
    public DbSet<WebhookEvent> WebhookEvents => Set<WebhookEvent>();
    public DbSet<AccessAuditEntry> AccessAuditEntries => Set<AccessAuditEntry>();
    public DbSet<SyncCheckpoint> SyncCheckpoints => Set<SyncCheckpoint>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        var sqlite = optionsBuilder.Options.Extensions.Any(extension => extension.Info.IsDatabaseProvider
            && extension.GetType().Assembly == typeof(SqliteDbContextOptionsBuilderExtensions).Assembly);
        if (sqlite)
        {
            // The shared migrations are scaffolded for SQL Server; SQLite has different type and identity annotations.
            optionsBuilder.ConfigureWarnings(warnings => warnings.Ignore(
                Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
        }
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        var tickets = model.Entity<TicketEntity>();
        tickets.Property(x => x.Id).ValueGeneratedNever();
        tickets.Property(x => x.Subject).HasMaxLength(500);
        tickets.Property(x => x.Category).HasMaxLength(200);
        tickets.Property(x => x.SubCategory).HasMaxLength(200);
        tickets.Property(x => x.Type).HasMaxLength(100);
        tickets.HasIndex(x => new { x.GroupId, x.Status, x.DueBy });
        tickets.HasIndex(x => x.CreatedAt);
        tickets.HasIndex(x => x.UpdatedAt);
        tickets.HasOne<GroupEntity>().WithMany().HasForeignKey(x => x.GroupId).OnDelete(DeleteBehavior.Restrict);
        tickets.HasOne<RequesterEntity>().WithMany().HasForeignKey(x => x.RequesterId).OnDelete(DeleteBehavior.Restrict);

        var changes = model.Entity<ChangeEntity>();
        changes.Property(x => x.Id).ValueGeneratedNever();
        changes.Property(x => x.Subject).HasMaxLength(500);
        changes.Property(x => x.RollbackPlan).HasMaxLength(4000);
        changes.Property(x => x.ApprovalDescription).HasMaxLength(200);
        changes.HasIndex(x => new { x.Status, x.PlannedStartDate });
        changes.HasIndex(x => x.UpdatedAt);

        var assets = model.Entity<AssetEntity>();
        assets.Property(x => x.Id).ValueGeneratedNever();
        assets.Property(x => x.Name).HasMaxLength(500);
        assets.HasIndex(x => x.DisplayId).IsUnique();
        assets.HasIndex(x => x.WarrantyExpires);
        assets.HasIndex(x => x.UpdatedAt);

        var agents = model.Entity<AgentEntity>();
        agents.Property(x => x.Id).ValueGeneratedNever();
        agents.Property(x => x.FirstName).HasMaxLength(200);
        agents.Property(x => x.LastName).HasMaxLength(200);
        agents.Property(x => x.Email).HasMaxLength(320);
        agents.HasIndex(x => x.Email);

        var groups = model.Entity<GroupEntity>();
        groups.Property(x => x.Id).ValueGeneratedNever();
        groups.Property(x => x.Name).HasMaxLength(200);

        var memberships = model.Entity<AgentGroupMembership>();
        memberships.HasKey(x => new { x.AgentId, x.GroupId });
        memberships.HasOne<AgentEntity>().WithMany(x => x.Memberships).HasForeignKey(x => x.AgentId);
        memberships.HasOne<GroupEntity>().WithMany().HasForeignKey(x => x.GroupId);

        var requesters = model.Entity<RequesterEntity>();
        requesters.Property(x => x.Id).ValueGeneratedNever();
        requesters.Property(x => x.FirstName).HasMaxLength(200);
        requesters.Property(x => x.LastName).HasMaxLength(200);
        requesters.Property(x => x.PrimaryEmail).HasMaxLength(320);
        requesters.HasIndex(x => x.PrimaryEmail);

        var events = model.Entity<WebhookEvent>();
        events.HasKey(x => new { x.Id, x.Step });
        events.Property(x => x.Id).HasMaxLength(150);
        events.Property(x => x.Step).HasMaxLength(30);

        var audit = model.Entity<AccessAuditEntry>();
        audit.Property(x => x.Email).HasMaxLength(320);
        audit.Property(x => x.Groups).HasMaxLength(4000);
        audit.Property(x => x.Reason).HasMaxLength(200);
        audit.HasIndex(x => new { x.AgentId, x.At });

        var checkpoints = model.Entity<SyncCheckpoint>();
        checkpoints.HasKey(x => x.Resource);
        checkpoints.Property(x => x.Resource).HasMaxLength(64);
    }
}
