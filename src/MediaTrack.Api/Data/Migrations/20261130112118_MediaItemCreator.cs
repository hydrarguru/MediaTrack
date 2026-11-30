using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediaTrack.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class MediaItemCreator : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Creator",
                table: "MediaItems",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Creator",
                table: "MediaItems");
        }
    }
}
