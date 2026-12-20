using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HemaFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceUnusedHoldReasons : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE blood_requests SET hold_reason = 'Shortage'
                WHERE hold_reason IN ('CriticalStock', 'PriorityReservation');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
