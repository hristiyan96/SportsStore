using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace SportsStore.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAdvertisements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Advertisements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Title = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    TargetPath = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    CreatedOn = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Advertisements", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Advertisements",
                columns: new[] { "Id", "CreatedOn", "IsActive", "Message", "SortOrder", "TargetPath", "Title" },
                values: new object[,]
                {
                    { 1, new DateTime(2026, 11, 18, 0, 0, 0, 0, DateTimeKind.Utc), true, "Order jerseys and shorts while the sizes are still on the shelf.", 1, "/Catalog?categoryId=2", "Season kit for clubs" },
                    { 2, new DateTime(2026, 11, 18, 0, 0, 0, 0, DateTimeKind.Utc), true, "The footwear wall is stocked for the next match.", 2, "/Catalog?categoryId=1", "Boots for firm ground" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Advertisements");
        }
    }
}
