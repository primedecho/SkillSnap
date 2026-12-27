using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SkillSnap.Api.Data.Migrations;

/// <inheritdoc />
public partial class _20261227153937_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "PortfolioUsers",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                Bio = table.Column<string>(type: "TEXT", maxLength: 1000, nullable: false),
                ProfileImageUrl = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_PortfolioUsers", x => x.Id);
                table.CheckConstraint("CK_PortfolioUsers_Id", "Id > 0");
            });

        migrationBuilder.CreateTable(
            name: "Projects",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Title = table.Column<string>(type: "TEXT", maxLength: 150, nullable: false),
                Description = table.Column<string>(type: "TEXT", maxLength: 2000, nullable: false),
                ImageUrl = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                PortfolioUserId = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Projects", x => x.Id);
                table.CheckConstraint("CK_Projects_Id", "Id > 0");
                table.CheckConstraint("CK_Projects_PortfolioUserId", "PortfolioUserId > 0");
                table.ForeignKey(
                    name: "FK_Projects_PortfolioUsers_PortfolioUserId",
                    column: x => x.PortfolioUserId,
                    principalTable: "PortfolioUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "Skills",
            columns: table => new
            {
                Id = table.Column<int>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                Name = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                Level = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                PortfolioUserId = table.Column<int>(type: "INTEGER", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Skills", x => x.Id);
                table.CheckConstraint("CK_Skills_Id", "Id > 0");
                table.CheckConstraint("CK_Skills_Level", "Level IN ('Beginner', 'Intermediate', 'Advanced', 'Expert')");
                table.CheckConstraint("CK_Skills_PortfolioUserId", "PortfolioUserId > 0");
                table.ForeignKey(
                    name: "FK_Skills_PortfolioUsers_PortfolioUserId",
                    column: x => x.PortfolioUserId,
                    principalTable: "PortfolioUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PortfolioUsers_Name",
            table: "PortfolioUsers",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Projects_PortfolioUserId_Title",
            table: "Projects",
            columns: new[] { "PortfolioUserId", "Title" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Skills_PortfolioUserId_Name",
            table: "Skills",
            columns: new[] { "PortfolioUserId", "Name" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Projects");

        migrationBuilder.DropTable(
            name: "Skills");

        migrationBuilder.DropTable(
            name: "PortfolioUsers");
    }
}
