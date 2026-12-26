using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ECommerceManagementSystem.Migrations
{
    /// <inheritdoc />
    public partial class AddVerificationToken : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "PasswordHash",
                table: "PendingRegistrations",
                newName: "ProtectedPassword");

            migrationBuilder.AddColumn<Guid>(
                name: "VerificationToken",
                table: "PendingRegistrations",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "VerificationToken",
                table: "PendingRegistrations");

            migrationBuilder.RenameColumn(
                name: "ProtectedPassword",
                table: "PendingRegistrations",
                newName: "PasswordHash");
        }
    }
}
