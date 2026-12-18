using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinikTakip.Migrations
{
    /// <inheritdoc />
    public partial class LinkVeterinarianAccount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ApplicationUserId",
                table: "Veterinarians",
                type: "text",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Veterinarians_ApplicationUserId",
                table: "Veterinarians",
                column: "ApplicationUserId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Veterinarians_AspNetUsers_ApplicationUserId",
                table: "Veterinarians",
                column: "ApplicationUserId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Veterinarians_AspNetUsers_ApplicationUserId",
                table: "Veterinarians");

            migrationBuilder.DropIndex(
                name: "IX_Veterinarians_ApplicationUserId",
                table: "Veterinarians");

            migrationBuilder.DropColumn(
                name: "ApplicationUserId",
                table: "Veterinarians");
        }
    }
}
