using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWishlistBucketFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "category",
                table: "planner_list_items",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "currency",
                table: "planner_list_items",
                type: "character(3)",
                fixedLength: true,
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "done_note",
                table: "planner_list_items",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "event_id",
                table: "planner_list_items",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "price",
                table: "planner_list_items",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "priority",
                table: "planner_list_items",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "target_date",
                table: "planner_list_items",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "url",
                table: "planner_list_items",
                type: "character varying(2048)",
                maxLength: 2048,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_planner_list_items_event_id",
                table: "planner_list_items",
                column: "event_id");

            migrationBuilder.AddForeignKey(
                name: "fk_planner_list_items_events_event_id",
                table: "planner_list_items",
                column: "event_id",
                principalTable: "events",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_planner_list_items_events_event_id",
                table: "planner_list_items");

            migrationBuilder.DropIndex(
                name: "ix_planner_list_items_event_id",
                table: "planner_list_items");

            migrationBuilder.DropColumn(
                name: "category",
                table: "planner_list_items");

            migrationBuilder.DropColumn(
                name: "currency",
                table: "planner_list_items");

            migrationBuilder.DropColumn(
                name: "done_note",
                table: "planner_list_items");

            migrationBuilder.DropColumn(
                name: "event_id",
                table: "planner_list_items");

            migrationBuilder.DropColumn(
                name: "price",
                table: "planner_list_items");

            migrationBuilder.DropColumn(
                name: "priority",
                table: "planner_list_items");

            migrationBuilder.DropColumn(
                name: "target_date",
                table: "planner_list_items");

            migrationBuilder.DropColumn(
                name: "url",
                table: "planner_list_items");
        }
    }
}
