using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace O.DND.TA.Database.Migrations;

/// <inheritdoc />
public partial class _20261217031722_AddVitalRecordedByName : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "recorded_by_name",
            table: "patient_vitals",
            type: "nvarchar(201)",
            maxLength: 201,
            nullable: false,
            defaultValue: "Unknown staff");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "recorded_by_name",
            table: "patient_vitals");
    }
}
