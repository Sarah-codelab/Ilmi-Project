using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ilmi.Modules.UsersIdentity.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddOtpChallengeLastSentAt : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "last_sent_at",
                schema: "users",
                table: "otp_challenges",
                type: "datetime2(3)",
                nullable: false,
                defaultValueSql: "SYSUTCDATETIME()");

            // Existing challenges: the last send is their creation (resends before this migration are not recorded).
            migrationBuilder.Sql("UPDATE [users].[otp_challenges] SET [last_sent_at] = [created_at]");

            migrationBuilder.CreateIndex(
                name: "ix_otp_challenges_target_last_sent",
                schema: "users",
                table: "otp_challenges",
                columns: new[] { "target_email", "last_sent_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_otp_challenges_target_last_sent",
                schema: "users",
                table: "otp_challenges");

            migrationBuilder.DropColumn(
                name: "last_sent_at",
                schema: "users",
                table: "otp_challenges");
        }
    }
}
