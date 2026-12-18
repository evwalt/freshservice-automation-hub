using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Hub;

public sealed class Snapshot
{
    public string Resource { get; set; } = "";
    public long Id { get; set; }
    public string Json { get; set; } = "";
    public DateTime UpdatedAt { get; set; }
    public string? Subject { get; set; }
    public long? GroupId { get; set; }
    public int Status { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? DueBy { get; set; }
    public DateTime? FirstRespondedAt { get; set; }
    public DateTime? WarrantyExpires { get; set; }
}
public sealed class EventRecord { public string Id { get; set; } = ""; public DateTime ProcessedAt { get; set; } }
public sealed class AuditRecord { public long Id { get; set; } public string Action { get; set; } = ""; public DateTime At { get; set; } }
public sealed class HubDb(DbContextOptions<HubDb> options) : DbContext(options)
{
    public DbSet<Snapshot> Snapshots => Set<Snapshot>();
    public DbSet<EventRecord> Events => Set<EventRecord>();
    public DbSet<AuditRecord> Audits => Set<AuditRecord>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Snapshot>().HasKey(x => new { x.Resource, x.Id });
        model.Entity<Snapshot>().Property(x => x.Resource).HasMaxLength(64);
        model.Entity<Snapshot>().HasIndex(x => new { x.Resource, x.GroupId, x.Status });
        model.Entity<EventRecord>().Property(x => x.Id).HasMaxLength(200);
    }
}

[DbContext(typeof(HubDb))]
[Migration("202612180001_Initial")]
public sealed class Initial : Migration
{
    protected override void Up(MigrationBuilder migration)
    {
        migration.CreateTable("Snapshots", t => new {
            Resource = t.Column<string>(maxLength: 64), Id = t.Column<long>(), Json = t.Column<string>(),
            UpdatedAt = t.Column<DateTime>(), Subject = t.Column<string>(nullable: true),
            GroupId = t.Column<long>(nullable: true), Status = t.Column<int>(),
            CreatedAt = t.Column<DateTime>(nullable: true), DueBy = t.Column<DateTime>(nullable: true),
            FirstRespondedAt = t.Column<DateTime>(nullable: true), WarrantyExpires = t.Column<DateTime>(nullable: true)
        }, constraints: t => t.PrimaryKey("PK_Snapshots", x => new { x.Resource, x.Id }));
        migration.CreateIndex("IX_Snapshots_Resource_GroupId_Status", "Snapshots", new[] { "Resource", "GroupId", "Status" });
        migration.CreateTable("Events", t => new { Id = t.Column<string>(maxLength: 200), ProcessedAt = t.Column<DateTime>() }, constraints: t => t.PrimaryKey("PK_Events", x => x.Id));
        migration.CreateTable("Audits", t => new { Id = t.Column<long>().Annotation("SqlServer:Identity", "1, 1").Annotation("Sqlite:Autoincrement", true), Action = t.Column<string>(), At = t.Column<DateTime>() }, constraints: t => t.PrimaryKey("PK_Audits", x => x.Id));
        if (ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
        {
            migration.Sql("CREATE VIEW dbo.SlaBreach AS SELECT * FROM Snapshots WHERE Resource='tickets' AND Status NOT IN (4,5) AND DueBy < SYSUTCDATETIME()");
            migration.Sql("CREATE VIEW dbo.TicketAging AS SELECT GroupId, COUNT(*) AS TicketCount, AVG(DATEDIFF(hour, CreatedAt, SYSUTCDATETIME())) AS AverageAgeHours FROM Snapshots WHERE Resource='tickets' AND Status NOT IN (4,5) GROUP BY GroupId");
            migration.Sql("CREATE VIEW dbo.AssetWarranty AS SELECT Id, Subject, WarrantyExpires FROM Snapshots WHERE Resource='assets'");
            migration.Sql("CREATE PROCEDURE dbo.SlaMetrics @GroupId bigint, @From datetime2, @To datetime2 AS SELECT COUNT(*) AS TicketCount, AVG(DATEDIFF(minute,CreatedAt,FirstRespondedAt)) AS AverageResponseMinutes FROM Snapshots WHERE Resource='tickets' AND GroupId=@GroupId AND CreatedAt>=@From AND CreatedAt<@To");
        }
    }
    protected override void Down(MigrationBuilder migration)
    {
        if (ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer")
        {
            migration.Sql("DROP PROCEDURE dbo.SlaMetrics; DROP VIEW dbo.SlaBreach, dbo.TicketAging, dbo.AssetWarranty;");
        }
        migration.DropTable("Snapshots"); migration.DropTable("Events"); migration.DropTable("Audits");
    }
}
