using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClientDashboard_API.Data.Migrations
{
    /// <inheritdoc />
    public partial class MakeClientStandaloneRosterEntity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SQL Server can't add IDENTITY to the existing Clients.Id, so the table is rebuilt with the same Ids
            migrationBuilder.CreateTable(
                name: "ClientsNew",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TrainerId = table.Column<int>(type: "int", nullable: true),
                    FirstName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Surname = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CurrentBlockSession = table.Column<int>(type: "int", nullable: false),
                    TotalBlockSessions = table.Column<int>(type: "int", nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    DeletedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ClientsNew", x => x.Id);
                });

            migrationBuilder.Sql(@"
                SET IDENTITY_INSERT [ClientsNew] ON;

                INSERT INTO [ClientsNew] ([Id], [TrainerId], [FirstName], [Surname], [IsActive], [CurrentBlockSession],
                    [TotalBlockSessions], [Notes], [CreatedAt], [IsDeleted], [DeletedAt])
                SELECT c.[Id], c.[TrainerId], u.[FirstName], u.[Surname], c.[IsActive], c.[CurrentBlockSession],
                    c.[TotalBlockSessions], c.[Notes], u.[CreatedAt], u.[IsDeleted], u.[DeletedAt]
                FROM [Clients] c
                INNER JOIN [Users] u ON u.[Id] = c.[Id];

                SET IDENTITY_INSERT [ClientsNew] OFF;");

            migrationBuilder.DropForeignKey(name: "FK_Workouts_Clients_ClientId", table: "Workouts");
            migrationBuilder.DropForeignKey(name: "FK_Payments_Clients_ClientId", table: "Payments");
            migrationBuilder.DropForeignKey(name: "FK_BookedSessionsSlots_Clients_ClientId", table: "BookedSessionsSlots");
            migrationBuilder.DropForeignKey(name: "FK_BookingSeries_Clients_ClientId", table: "BookingSeries");
            migrationBuilder.DropForeignKey(name: "FK_Notifications_Clients_ClientId", table: "Notifications");
            migrationBuilder.DropForeignKey(name: "FK_ClientDailyFeatures_Clients_ClientId", table: "ClientDailyFeatures");
            migrationBuilder.DropForeignKey(name: "FK_ClientChurnLabels_Clients_ClientId", table: "ClientChurnLabels");
            migrationBuilder.DropForeignKey(name: "FK_Clients_Trainers_TrainerId", table: "Clients");

            // must go before the Users delete, otherwise that delete cascades into the old Clients rows
            migrationBuilder.DropForeignKey(name: "FK_Clients_Users_Id", table: "Clients");

            migrationBuilder.Sql(@"
                DELETE FROM [Notifications] WHERE [Audience] = 2;

                DELETE FROM [NotificationRecipientStatuses] WHERE [UserId] IN (SELECT [Id] FROM [Clients]);

                DELETE FROM [PasswordResetTokens] WHERE [UserId] IN (SELECT [Id] FROM [Clients]);

                DELETE FROM [Users] WHERE [Id] IN (SELECT [Id] FROM [Clients]);");

            migrationBuilder.DropTable(name: "Clients");

            migrationBuilder.RenameTable(name: "ClientsNew", newName: "Clients");

            migrationBuilder.Sql("EXEC sp_rename N'[PK_ClientsNew]', N'PK_Clients', N'OBJECT';");

            migrationBuilder.CreateIndex(
                name: "IX_Clients_TrainerId",
                table: "Clients",
                column: "TrainerId");

            migrationBuilder.AddForeignKey(
                name: "FK_Clients_Trainers_TrainerId",
                table: "Clients",
                column: "TrainerId",
                principalTable: "Trainers",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Workouts_Clients_ClientId",
                table: "Workouts",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Payments_Clients_ClientId",
                table: "Payments",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_BookedSessionsSlots_Clients_ClientId",
                table: "BookedSessionsSlots",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_BookingSeries_Clients_ClientId",
                table: "BookingSeries",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Notifications_Clients_ClientId",
                table: "Notifications",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_ClientDailyFeatures_Clients_ClientId",
                table: "ClientDailyFeatures",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ClientChurnLabels_Clients_ClientId",
                table: "ClientChurnLabels",
                column: "ClientId",
                principalTable: "Clients",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // client logins, contact details and client notifications are deleted by Up, so restore a backup instead
            throw new NotSupportedException("MakeClientStandaloneRosterEntity is irreversible; restore the database from a backup taken before it was applied.");
        }
    }
}
