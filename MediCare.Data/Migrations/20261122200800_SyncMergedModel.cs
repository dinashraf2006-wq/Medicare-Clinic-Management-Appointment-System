using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MediCare.Data.Migrations
{
    /// <inheritdoc />
    public partial class SyncMergedModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing demo databases already have the shared booking schema.
            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'Appointments')
                    AND name = N'UX_Appointments_Doctor_Slot_Active')
                BEGIN
                    DROP INDEX [IX_Appointments_DoctorId] ON [Appointments];
                    DROP INDEX [IX_Appointments_PatientId] ON [Appointments];
                    ALTER TABLE [Appointments] ALTER COLUMN [PatientNotes] nvarchar(500) NULL;
                    ALTER TABLE [Appointments] ALTER COLUMN [AppointmentDate] date NOT NULL;
                    CREATE INDEX [IX_Appointments_PatientId_AppointmentDate] ON [Appointments] ([PatientId], [AppointmentDate]);
                    CREATE UNIQUE INDEX [UX_Appointments_Doctor_Slot_Active]
                        ON [Appointments] ([DoctorId], [AppointmentDate], [StartTime])
                        WHERE [Status] IN ('Pending', 'Confirmed');
                END
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Appointments_PatientId_AppointmentDate",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "UX_Appointments_Doctor_Slot_Active",
                table: "Appointments");

            migrationBuilder.AlterColumn<string>(
                name: "PatientNotes",
                table: "Appointments",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldNullable: true);

            migrationBuilder.AlterColumn<DateTime>(
                name: "AppointmentDate",
                table: "Appointments",
                type: "datetime2",
                nullable: false,
                oldClrType: typeof(DateTime),
                oldType: "date");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_DoctorId",
                table: "Appointments",
                column: "DoctorId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_PatientId",
                table: "Appointments",
                column: "PatientId");
        }
    }
}
