using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinik.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddPerformanceIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_VeterinarianAvailabilities_VeterinarianId",
                table: "VeterinarianAvailabilities");

            migrationBuilder.DropIndex(
                name: "IX_VaccinationRecords_PetId",
                table: "VaccinationRecords");

            migrationBuilder.DropIndex(
                name: "IX_Services_ClinicId",
                table: "Services");

            migrationBuilder.DropIndex(
                name: "IX_Pets_OwnerId",
                table: "Pets");

            migrationBuilder.DropIndex(
                name: "IX_McpApiTokens_UserId",
                table: "McpApiTokens");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_PetId",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_ServiceId",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_VeterinarianId",
                table: "Appointments");

            migrationBuilder.CreateIndex(
                name: "IX_VetAvailabilities_Vet_Day_Avail",
                table: "VeterinarianAvailabilities",
                columns: new[] { "VeterinarianId", "DayOfWeek", "IsAvailable" });

            migrationBuilder.CreateIndex(
                name: "IX_Vaccinations_DateAdministered_Desc",
                table: "VaccinationRecords",
                column: "DateAdministered",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_Vaccinations_NextDueDate",
                table: "VaccinationRecords",
                column: "NextDueDate");

            migrationBuilder.CreateIndex(
                name: "IX_Vaccinations_Pet_DateDesc",
                table: "VaccinationRecords",
                columns: new[] { "PetId", "DateAdministered" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Services_Clinic_Active",
                table: "Services",
                columns: new[] { "ClinicId", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_Pets_Name",
                table: "Pets",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "IX_Pets_Owner_Name",
                table: "Pets",
                columns: new[] { "OwnerId", "Name" });

            migrationBuilder.CreateIndex(
                name: "IX_McpApiTokens_User_CreatedDesc",
                table: "McpApiTokens",
                columns: new[] { "UserId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_Pet_StartDesc",
                table: "Appointments",
                columns: new[] { "PetId", "StartDateTime" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_Service_Start",
                table: "Appointments",
                columns: new[] { "ServiceId", "StartDateTime" });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_StartDateTime_Desc",
                table: "Appointments",
                column: "StartDateTime",
                descending: new bool[0]);

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_Status_StartDesc",
                table: "Appointments",
                columns: new[] { "Status", "StartDateTime" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_Vet_Status_TimeRange",
                table: "Appointments",
                columns: new[] { "VeterinarianId", "Status", "StartDateTime", "EndDateTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_VetAvailabilities_Vet_Day_Avail",
                table: "VeterinarianAvailabilities");

            migrationBuilder.DropIndex(
                name: "IX_Vaccinations_DateAdministered_Desc",
                table: "VaccinationRecords");

            migrationBuilder.DropIndex(
                name: "IX_Vaccinations_NextDueDate",
                table: "VaccinationRecords");

            migrationBuilder.DropIndex(
                name: "IX_Vaccinations_Pet_DateDesc",
                table: "VaccinationRecords");

            migrationBuilder.DropIndex(
                name: "IX_Services_Clinic_Active",
                table: "Services");

            migrationBuilder.DropIndex(
                name: "IX_Pets_Name",
                table: "Pets");

            migrationBuilder.DropIndex(
                name: "IX_Pets_Owner_Name",
                table: "Pets");

            migrationBuilder.DropIndex(
                name: "IX_McpApiTokens_User_CreatedDesc",
                table: "McpApiTokens");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_Pet_StartDesc",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_Service_Start",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_StartDateTime_Desc",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_Status_StartDesc",
                table: "Appointments");

            migrationBuilder.DropIndex(
                name: "IX_Appointments_Vet_Status_TimeRange",
                table: "Appointments");

            migrationBuilder.CreateIndex(
                name: "IX_VeterinarianAvailabilities_VeterinarianId",
                table: "VeterinarianAvailabilities",
                column: "VeterinarianId");

            migrationBuilder.CreateIndex(
                name: "IX_VaccinationRecords_PetId",
                table: "VaccinationRecords",
                column: "PetId");

            migrationBuilder.CreateIndex(
                name: "IX_Services_ClinicId",
                table: "Services",
                column: "ClinicId");

            migrationBuilder.CreateIndex(
                name: "IX_Pets_OwnerId",
                table: "Pets",
                column: "OwnerId");

            migrationBuilder.CreateIndex(
                name: "IX_McpApiTokens_UserId",
                table: "McpApiTokens",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_PetId",
                table: "Appointments",
                column: "PetId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_ServiceId",
                table: "Appointments",
                column: "ServiceId");

            migrationBuilder.CreateIndex(
                name: "IX_Appointments_VeterinarianId",
                table: "Appointments",
                column: "VeterinarianId");
        }
    }
}
