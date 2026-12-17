using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using O.DND.TA.Database.Models;

#nullable disable

namespace O.DND.TA.Database.Migrations;

[DbContext(typeof(AppDbContext))]
[Migration("20261217080000_AddDoctorOtpAndAppointmentDoctor")]
public partial class AddDoctorOtpAndAppointmentDoctor : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "DoctorId",
            table: "Appointments",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "CountryCode",
            table: "Doctors",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");

        migrationBuilder.AddColumn<string>(
            name: "PhoneNumber",
            table: "Doctors",
            type: "nvarchar(max)",
            nullable: false,
            defaultValue: "");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "DoctorId", table: "Appointments");
        migrationBuilder.DropColumn(name: "CountryCode", table: "Doctors");
        migrationBuilder.DropColumn(name: "PhoneNumber", table: "Doctors");
    }
}
