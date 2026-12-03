using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ilmi.Modules.Platform.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAttachments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "attachments",
                schema: "platform",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    original_file_name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    stored_file_name = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    file_extension = table.Column<string>(type: "varchar(10)", unicode: false, maxLength: 10, nullable: false),
                    content_type = table.Column<string>(type: "varchar(150)", unicode: false, maxLength: 150, nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    storage_path = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    sha256 = table.Column<byte[]>(type: "binary(32)", nullable: true),
                    uploaded_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    uploaded_at = table.Column<DateTime>(type: "datetime2(3)", nullable: false, defaultValueSql: "SYSUTCDATETIME()"),
                    is_deleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    deleted_at = table.Column<DateTime>(type: "datetime2(3)", nullable: true),
                    deleted_by_user_id = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attachments", x => x.id);
                    table.CheckConstraint("ck_attachments_size_bytes", "[size_bytes] > 0");
                    table.CheckConstraint("ck_attachments_soft_delete", "([is_deleted] = 0 AND [deleted_at] IS NULL AND [deleted_by_user_id] IS NULL) OR ([is_deleted] = 1 AND [deleted_at] IS NOT NULL)");
                });

            migrationBuilder.CreateIndex(
                name: "ix_attachments_deleted_at",
                schema: "platform",
                table: "attachments",
                column: "deleted_at",
                filter: "[is_deleted] = 1");

            migrationBuilder.CreateIndex(
                name: "ix_attachments_sha256",
                schema: "platform",
                table: "attachments",
                column: "sha256",
                filter: "[sha256] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_attachments_uploaded_by_uploaded_at",
                schema: "platform",
                table: "attachments",
                columns: new[] { "uploaded_by_user_id", "uploaded_at" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "ux_attachments_storage_path",
                schema: "platform",
                table: "attachments",
                column: "storage_path",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "attachments",
                schema: "platform");
        }
    }
}
