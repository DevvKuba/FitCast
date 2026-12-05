using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FitCast.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class BackfillNotificationAudienceToTrainer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [Notifications] SET [Audience] = 1;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
