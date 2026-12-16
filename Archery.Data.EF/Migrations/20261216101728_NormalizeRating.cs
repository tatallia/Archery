using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Archery.Data.EF.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeRating : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Target_Points",
                table: "score");

            migrationBuilder.RenameColumn(
                name: "points",
                table: "score",
                newName: "rating_id");

            migrationBuilder.CreateTable(
                name: "rating",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    arrow_number = table.Column<int>(type: "int", nullable: false),
                    points = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_rating", x => x.id);
                    table.CheckConstraint("CK_Rating_Points_ArrowNumber", "(arrow_number = 1 AND points IN (20, 18, 16)) OR (arrow_number = 2 AND points IN (14, 12, 10)) OR (arrow_number = 3 AND points IN (8, 6, 4, 0))");
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.InsertData(
                table: "rating",
                columns: new[] { "id", "arrow_number", "points" },
                values: new object[,]
                {
                    { 1, 1, 20 },
                    { 2, 1, 18 },
                    { 3, 1, 16 },
                    { 4, 2, 14 },
                    { 5, 2, 12 },
                    { 6, 2, 10 },
                    { 7, 3, 8 },
                    { 8, 3, 6 },
                    { 9, 3, 4 },
                    { 10, 3, 0 }
                });

            migrationBuilder.CreateIndex(
                name: "ix_score_rating_id",
                table: "score",
                column: "rating_id");

            migrationBuilder.CreateIndex(
                name: "ix_rating_arrow_number_points",
                table: "rating",
                columns: new[] { "arrow_number", "points" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "fk_score_rating_rating_id",
                table: "score",
                column: "rating_id",
                principalTable: "rating",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_score_rating_rating_id",
                table: "score");

            migrationBuilder.DropTable(
                name: "rating");

            migrationBuilder.DropIndex(
                name: "ix_score_rating_id",
                table: "score");

            migrationBuilder.RenameColumn(
                name: "rating_id",
                table: "score",
                newName: "points");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Target_Points",
                table: "score",
                sql: "Points IN (0, 4, 6, 8, 10, 12, 14, 16, 18, 20)");
        }
    }
}
