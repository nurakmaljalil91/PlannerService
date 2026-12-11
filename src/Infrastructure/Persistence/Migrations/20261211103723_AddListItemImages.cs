using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddListItemImages : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "image_file_id",
                table: "planner_list_items",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "image_url",
                table: "planner_list_items",
                type: "character varying(2048)",
                maxLength: 2048,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "image_file_id",
                table: "planner_list_items");

            migrationBuilder.DropColumn(
                name: "image_url",
                table: "planner_list_items");
        }
    }
}
