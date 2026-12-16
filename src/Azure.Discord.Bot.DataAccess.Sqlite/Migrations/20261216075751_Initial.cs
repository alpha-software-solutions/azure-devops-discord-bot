using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Azure.Discord.Bot.DataAccess.Sqlite.Migrations;

/// <inheritdoc />
public partial class _20261216075751_Initial : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "servers",
            columns: table => new
            {
                id = table.Column<ulong>(type: "INTEGER", nullable: false),
                alias = table.Column<string>(type: "TEXT", nullable: false),
                key = table.Column<string>(type: "TEXT", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_servers", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "linked_server_organizations",
            columns: table => new
            {
                id = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                display_name = table.Column<string>(type: "TEXT", nullable: false),
                organization_url = table.Column<string>(type: "TEXT", nullable: true),
                token = table.Column<string>(type: "TEXT", nullable: true),
                server_id = table.Column<ulong>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_linked_server_organizations", x => x.id);
                table.ForeignKey(
                    name: "FK_linked_server_organizations_servers_server_id",
                    column: x => x.server_id,
                    principalTable: "servers",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "subscriptions",
            columns: table => new
            {
                id = table.Column<string>(type: "TEXT", nullable: false),
                channel_id = table.Column<ulong>(type: "INTEGER", nullable: false),
                event_type = table.Column<string>(type: "TEXT", nullable: false),
                organization_id = table.Column<long>(type: "INTEGER", nullable: false),
                project_id = table.Column<string>(type: "TEXT", nullable: true),
                target_branch = table.Column<string>(type: "TEXT", nullable: true),
                repository_name = table.Column<string>(type: "TEXT", nullable: true),
                reviewer_names = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_subscriptions", x => x.id);
                table.ForeignKey(
                    name: "FK_subscriptions_linked_server_organizations_organization_id",
                    column: x => x.organization_id,
                    principalTable: "linked_server_organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_linked_server_organizations_server_id",
            table: "linked_server_organizations",
            column: "server_id");

        migrationBuilder.CreateIndex(
            name: "IX_subscriptions_organization_id",
            table: "subscriptions",
            column: "organization_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "subscriptions");

        migrationBuilder.DropTable(
            name: "linked_server_organizations");

        migrationBuilder.DropTable(
            name: "servers");
    }
}
