using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediaTrack.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class MediaItemRefreshFailedAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RefreshFailedAt",
                table: "MediaItems",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "RefreshFailedAt",
                table: "MediaItems");
        }
    }
}
