using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SCADAHMI_API.Migrations
{
    /// <inheritdoc />
    public partial class RenameCommandEventChanged : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Changed",
                table: "CommandEvents",
                newName: "VersionChanged");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "VersionChanged",
                table: "CommandEvents",
                newName: "Changed");
        }
    }
}
