using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace O.DND.TA.Database.Migrations;

/// <inheritdoc />
public partial class _20261217025308_AddClinicalStaffAndPatientVitals : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "clinical_staff",
            columns: table => new
            {
                Id = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                FirstName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                LastName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Role = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                IdType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                IdentificationNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                CountryCode = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                PhoneNumber = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_clinical_staff", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "patient_vitals",
            columns: table => new
            {
                vital_id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                patient_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                appointment_id = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                recorded_by = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                recorded_role = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                recorded_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                systolic_bp = table.Column<int>(type: "int", nullable: true),
                diastolic_bp = table.Column<int>(type: "int", nullable: true),
                heart_rate = table.Column<int>(type: "int", nullable: true),
                temperature_c = table.Column<decimal>(type: "decimal(4,1)", precision: 4, scale: 1, nullable: true),
                temperature_site = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                spo2_percent = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                respiratory_rate = table.Column<int>(type: "int", nullable: true),
                height_cm = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                weight_kg = table.Column<decimal>(type: "decimal(6,2)", precision: 6, scale: 2, nullable: true),
                bmi = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                source = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                is_voided = table.Column<bool>(type: "bit", nullable: false),
                voided_at = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                voided_by = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                void_reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                correction_vital_id = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_patient_vitals", x => x.vital_id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_clinical_staff_IdType_IdentificationNumber",
            table: "clinical_staff",
            columns: new[] { "IdType", "IdentificationNumber" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_patient_vitals_appointment_id",
            table: "patient_vitals",
            column: "appointment_id");

        migrationBuilder.CreateIndex(
            name: "IX_patient_vitals_patient_id_recorded_at",
            table: "patient_vitals",
            columns: new[] { "patient_id", "recorded_at" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "clinical_staff");

        migrationBuilder.DropTable(
            name: "patient_vitals");
    }
}
