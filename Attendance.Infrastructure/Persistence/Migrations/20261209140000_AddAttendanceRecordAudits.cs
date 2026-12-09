using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Attendance.Infrastructure.Persistence;

#nullable disable

namespace Attendance.Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(AttendanceDbContext))]
    [Migration("20261209140000_AddAttendanceRecordAudits")]
    public partial class AddAttendanceRecordAudits : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AttendanceRecordAudits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordId = table.Column<int>(type: "int", nullable: false),
                    ChangedByUserId = table.Column<int>(type: "int", nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    OldJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    NewJson = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttendanceRecordAudits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttendanceRecordAudits_AttendanceRecords_RecordId",
                        column: x => x.RecordId,
                        principalTable: "AttendanceRecords",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttendanceRecordAudits_Users_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecordAudits_ChangedByUserId",
                table: "AttendanceRecordAudits",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_AttendanceRecordAudits_RecordId",
                table: "AttendanceRecordAudits",
                column: "RecordId");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "AttendanceRecordAudits");
        }
    }
}
