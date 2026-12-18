using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Hub.Data.Migrations
{
    public partial class InitialCreate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SQL Server is the scaffolded provider. SQLite requires its own storage classes.
            var sqlServer = ActiveProvider == "Microsoft.EntityFrameworkCore.SqlServer";
            migrationBuilder.CreateTable(
                name: "AccessAuditEntries",
                columns: table => new
                {
                    Id = table.Column<long>(type: sqlServer ? "bigint" : "INTEGER", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1")
                        .Annotation("Sqlite:Autoincrement", true),
                    AgentId = table.Column<long>(type: sqlServer ? "bigint" : "INTEGER", nullable: false),
                    Email = table.Column<string>(type: sqlServer ? "nvarchar(320)" : "TEXT", maxLength: 320, nullable: false),
                    Active = table.Column<bool>(type: sqlServer ? "bit" : "INTEGER", nullable: false),
                    Groups = table.Column<string>(type: sqlServer ? "nvarchar(4000)" : "TEXT", maxLength: 4000, nullable: false),
                    Reason = table.Column<string>(type: sqlServer ? "nvarchar(200)" : "TEXT", maxLength: 200, nullable: false),
                    At = table.Column<DateTime>(type: sqlServer ? "datetime2" : "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AccessAuditEntries", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Agents",
                columns: table => new
                {
                    Id = table.Column<long>(type: sqlServer ? "bigint" : "INTEGER", nullable: false),
                    FirstName = table.Column<string>(type: sqlServer ? "nvarchar(200)" : "TEXT", maxLength: 200, nullable: false),
                    LastName = table.Column<string>(type: sqlServer ? "nvarchar(200)" : "TEXT", maxLength: 200, nullable: true),
                    Email = table.Column<string>(type: sqlServer ? "nvarchar(320)" : "TEXT", maxLength: 320, nullable: false),
                    Active = table.Column<bool>(type: sqlServer ? "bit" : "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Agents", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Assets",
                columns: table => new
                {
                    Id = table.Column<long>(type: sqlServer ? "bigint" : "INTEGER", nullable: false),
                    DisplayId = table.Column<long>(type: sqlServer ? "bigint" : "INTEGER", nullable: false),
                    Name = table.Column<string>(type: sqlServer ? "nvarchar(500)" : "TEXT", maxLength: 500, nullable: false),
                    UserId = table.Column<long>(type: sqlServer ? "bigint" : "INTEGER", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: sqlServer ? "datetime2" : "TEXT", nullable: false),
                    WarrantyExpires = table.Column<DateTime>(type: sqlServer ? "datetime2" : "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Assets", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Changes",
                columns: table => new
                {
                    Id = table.Column<long>(type: sqlServer ? "bigint" : "INTEGER", nullable: false),
                    Subject = table.Column<string>(type: sqlServer ? "nvarchar(500)" : "TEXT", maxLength: 500, nullable: false),
                    Status = table.Column<int>(type: sqlServer ? "int" : "INTEGER", nullable: false),
                    Risk = table.Column<int>(type: sqlServer ? "int" : "INTEGER", nullable: false),
                    Impact = table.Column<int>(type: sqlServer ? "int" : "INTEGER", nullable: false),
                    PlannedStartDate = table.Column<DateTime>(type: sqlServer ? "datetime2" : "TEXT", nullable: true),
                    PlannedEndDate = table.Column<DateTime>(type: sqlServer ? "datetime2" : "TEXT", nullable: true),
                    UpdatedAt = table.Column<DateTime>(type: sqlServer ? "datetime2" : "TEXT", nullable: false),
                    RollbackPlan = table.Column<string>(type: sqlServer ? "nvarchar(4000)" : "TEXT", maxLength: 4000, nullable: true),
                    ApprovalStatus = table.Column<int>(type: sqlServer ? "int" : "INTEGER", nullable: true),
                    ApprovalDescription = table.Column<string>(type: sqlServer ? "nvarchar(200)" : "TEXT", maxLength: 200, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Changes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Groups",
                columns: table => new
                {
                    Id = table.Column<long>(type: sqlServer ? "bigint" : "INTEGER", nullable: false),
                    Name = table.Column<string>(type: sqlServer ? "nvarchar(200)" : "TEXT", maxLength: 200, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Groups", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Requesters",
                columns: table => new
                {
                    Id = table.Column<long>(type: sqlServer ? "bigint" : "INTEGER", nullable: false),
                    FirstName = table.Column<string>(type: sqlServer ? "nvarchar(200)" : "TEXT", maxLength: 200, nullable: false),
                    LastName = table.Column<string>(type: sqlServer ? "nvarchar(200)" : "TEXT", maxLength: 200, nullable: true),
                    PrimaryEmail = table.Column<string>(type: sqlServer ? "nvarchar(320)" : "TEXT", maxLength: 320, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Requesters", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SyncCheckpoints",
                columns: table => new
                {
                    Resource = table.Column<string>(type: sqlServer ? "nvarchar(64)" : "TEXT", maxLength: 64, nullable: false),
                    UpdatedSince = table.Column<DateTime>(type: sqlServer ? "datetime2" : "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SyncCheckpoints", x => x.Resource);
                });

            migrationBuilder.CreateTable(
                name: "WebhookEvents",
                columns: table => new
                {
                    Id = table.Column<string>(type: sqlServer ? "nvarchar(150)" : "TEXT", maxLength: 150, nullable: false),
                    Step = table.Column<string>(type: sqlServer ? "nvarchar(30)" : "TEXT", maxLength: 30, nullable: false),
                    ProcessedAt = table.Column<DateTime>(type: sqlServer ? "datetime2" : "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WebhookEvents", x => new { x.Id, x.Step });
                });

            migrationBuilder.CreateTable(
                name: "AgentGroupMemberships",
                columns: table => new
                {
                    AgentId = table.Column<long>(type: sqlServer ? "bigint" : "INTEGER", nullable: false),
                    GroupId = table.Column<long>(type: sqlServer ? "bigint" : "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AgentGroupMemberships", x => new { x.AgentId, x.GroupId });
                    table.ForeignKey(
                        name: "FK_AgentGroupMemberships_Agents_AgentId",
                        column: x => x.AgentId,
                        principalTable: "Agents",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AgentGroupMemberships_Groups_GroupId",
                        column: x => x.GroupId,
                        principalTable: "Groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Tickets",
                columns: table => new
                {
                    Id = table.Column<long>(type: sqlServer ? "bigint" : "INTEGER", nullable: false),
                    Subject = table.Column<string>(type: sqlServer ? "nvarchar(500)" : "TEXT", maxLength: 500, nullable: false),
                    Status = table.Column<int>(type: sqlServer ? "int" : "INTEGER", nullable: false),
                    Priority = table.Column<int>(type: sqlServer ? "int" : "INTEGER", nullable: false),
                    GroupId = table.Column<long>(type: sqlServer ? "bigint" : "INTEGER", nullable: true),
                    RequesterId = table.Column<long>(type: sqlServer ? "bigint" : "INTEGER", nullable: true),
                    Category = table.Column<string>(type: sqlServer ? "nvarchar(200)" : "TEXT", maxLength: 200, nullable: true),
                    SubCategory = table.Column<string>(type: sqlServer ? "nvarchar(200)" : "TEXT", maxLength: 200, nullable: true),
                    Type = table.Column<string>(type: sqlServer ? "nvarchar(100)" : "TEXT", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: sqlServer ? "datetime2" : "TEXT", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: sqlServer ? "datetime2" : "TEXT", nullable: false),
                    DueBy = table.Column<DateTime>(type: sqlServer ? "datetime2" : "TEXT", nullable: true),
                    FrDueBy = table.Column<DateTime>(type: sqlServer ? "datetime2" : "TEXT", nullable: true),
                    FirstRespondedAt = table.Column<DateTime>(type: sqlServer ? "datetime2" : "TEXT", nullable: true),
                    ResolvedAt = table.Column<DateTime>(type: sqlServer ? "datetime2" : "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tickets", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Tickets_Groups_GroupId",
                        column: x => x.GroupId,
                        principalTable: "Groups",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Tickets_Requesters_RequesterId",
                        column: x => x.RequesterId,
                        principalTable: "Requesters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AccessAuditEntries_AgentId_At",
                table: "AccessAuditEntries",
                columns: new[] { "AgentId", "At" });

            migrationBuilder.CreateIndex(
                name: "IX_AgentGroupMemberships_GroupId",
                table: "AgentGroupMemberships",
                column: "GroupId");

            migrationBuilder.CreateIndex(
                name: "IX_Agents_Email",
                table: "Agents",
                column: "Email");

            migrationBuilder.CreateIndex(
                name: "IX_Assets_DisplayId",
                table: "Assets",
                column: "DisplayId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Assets_UpdatedAt",
                table: "Assets",
                column: "UpdatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Assets_WarrantyExpires",
                table: "Assets",
                column: "WarrantyExpires");

            migrationBuilder.CreateIndex(
                name: "IX_Changes_Status_PlannedStartDate",
                table: "Changes",
                columns: new[] { "Status", "PlannedStartDate" });

            migrationBuilder.CreateIndex(
                name: "IX_Changes_UpdatedAt",
                table: "Changes",
                column: "UpdatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Requesters_PrimaryEmail",
                table: "Requesters",
                column: "PrimaryEmail");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_CreatedAt",
                table: "Tickets",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_GroupId_Status_DueBy",
                table: "Tickets",
                columns: new[] { "GroupId", "Status", "DueBy" });

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_RequesterId",
                table: "Tickets",
                column: "RequesterId");

            migrationBuilder.CreateIndex(
                name: "IX_Tickets_UpdatedAt",
                table: "Tickets",
                column: "UpdatedAt");

        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop dependents before the tables they reference.
            migrationBuilder.DropTable(name: "AccessAuditEntries");
            migrationBuilder.DropTable(name: "AgentGroupMemberships");
            migrationBuilder.DropTable(name: "Assets");
            migrationBuilder.DropTable(name: "Changes");
            migrationBuilder.DropTable(name: "SyncCheckpoints");
            migrationBuilder.DropTable(name: "Tickets");
            migrationBuilder.DropTable(name: "WebhookEvents");
            migrationBuilder.DropTable(name: "Agents");
            migrationBuilder.DropTable(name: "Groups");
            migrationBuilder.DropTable(name: "Requesters");
        }
    }
}
