using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations;

/// <inheritdoc />
public partial class AddSoftDeleteForRoomAndSpeaker : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Rooms_ConferenceId_Name",
            table: "Rooms");

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "DeletedAt",
            table: "Speakers",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "DeletedAt",
            table: "Rooms",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Rooms_ConferenceId_Name",
            table: "Rooms",
            columns: new[] { "ConferenceId", "Name" },
            unique: true,
            filter: "\"DeletedAt\" IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_Rooms_ConferenceId_Name",
            table: "Rooms");

        migrationBuilder.DropColumn(
            name: "DeletedAt",
            table: "Speakers");

        migrationBuilder.DropColumn(
            name: "DeletedAt",
            table: "Rooms");

        migrationBuilder.CreateIndex(
            name: "IX_Rooms_ConferenceId_Name",
            table: "Rooms",
            columns: new[] { "ConferenceId", "Name" },
            unique: true);
    }
}
