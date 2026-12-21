using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HemaFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddVersionToDonorsAndDonations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "donors",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);

            migrationBuilder.AddColumn<uint>(
                name: "xmin",
                table: "donations",
                type: "xid",
                rowVersion: true,
                nullable: false,
                defaultValue: 0u);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "xmin",
                table: "donors");

            migrationBuilder.DropColumn(
                name: "xmin",
                table: "donations");
        }
    }
}
