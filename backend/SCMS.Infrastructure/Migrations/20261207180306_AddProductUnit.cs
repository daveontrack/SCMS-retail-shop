using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SCMS.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProductUnit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Conditional add so this migration is safe on databases where the
            // column was already added manually (e.g. existing development DB).
            migrationBuilder.Sql(
                "ALTER TABLE \"Products\" ADD COLUMN IF NOT EXISTS \"Unit\" varchar(20) NOT NULL DEFAULT 'piece';");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE \"Products\" DROP COLUMN IF EXISTS \"Unit\";");
        }
    }
}
