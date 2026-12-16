using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace HemaFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "blood_establishments",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_blood_establishments", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "donors",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    first_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    last_name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    date_of_birth = table.Column<DateOnly>(type: "date", nullable: false),
                    email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    blood_establishment_id = table.Column<int>(type: "integer", nullable: false),
                    blood_group_abo = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    blood_group_is_rh_d_positive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_donors", x => x.id);
                    table.ForeignKey(
                        name: "fk_donors_blood_establishments_blood_establishment_id",
                        column: x => x.blood_establishment_id,
                        principalTable: "blood_establishments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "hospitals",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    code = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    blood_establishment_id = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_hospitals", x => x.id);
                    table.ForeignKey(
                        name: "fk_hospitals_blood_establishments_blood_establishment_id",
                        column: x => x.blood_establishment_id,
                        principalTable: "blood_establishments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "donations",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    donor_id = table.Column<int>(type: "integer", nullable: false),
                    blood_establishment_id = table.Column<int>(type: "integer", nullable: false),
                    date = table.Column<DateOnly>(type: "date", nullable: false),
                    volume_ml = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    tested_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    test_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_donations", x => x.id);
                    table.ForeignKey(
                        name: "fk_donations_blood_establishments_blood_establishment_id",
                        column: x => x.blood_establishment_id,
                        principalTable: "blood_establishments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_donations_donors_donor_id",
                        column: x => x.donor_id,
                        principalTable: "donors",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "blood_requests",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    hospital_id = table.Column<int>(type: "integer", nullable: false),
                    blood_establishment_id = table.Column<int>(type: "integer", nullable: false),
                    component_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    patient_abo_group = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: true),
                    patient_is_rh_d_positive = table.Column<bool>(type: "boolean", nullable: true),
                    quantity = table.Column<int>(type: "integer", nullable: false),
                    priority = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    hold_reason = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    issued_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    issue_date = table.Column<DateOnly>(type: "date", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_blood_requests", x => x.id);
                    table.ForeignKey(
                        name: "fk_blood_requests_blood_establishments_blood_establishment_id",
                        column: x => x.blood_establishment_id,
                        principalTable: "blood_establishments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_blood_requests_hospitals_hospital_id",
                        column: x => x.hospital_id,
                        principalTable: "hospitals",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "blood_units",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    donation_id = table.Column<int>(type: "integer", nullable: false),
                    blood_establishment_id = table.Column<int>(type: "integer", nullable: false),
                    component_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    volume_ml = table.Column<int>(type: "integer", nullable: false),
                    expiry_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    discard_reason = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    blood_request_id = table.Column<int>(type: "integer", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                    blood_group_abo = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    blood_group_is_rh_d_positive = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_blood_units", x => x.id);
                    table.ForeignKey(
                        name: "fk_blood_units_blood_establishments_blood_establishment_id",
                        column: x => x.blood_establishment_id,
                        principalTable: "blood_establishments",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_blood_units_blood_requests_blood_request_id",
                        column: x => x.blood_request_id,
                        principalTable: "blood_requests",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_blood_units_donations_donation_id",
                        column: x => x.donation_id,
                        principalTable: "donations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_blood_establishments_code",
                table: "blood_establishments",
                column: "code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_blood_requests_blood_establishment_id_status_priority_creat",
                table: "blood_requests",
                columns: new[] { "blood_establishment_id", "status", "priority", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_blood_requests_hospital_id_status",
                table: "blood_requests",
                columns: new[] { "hospital_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_blood_units_blood_establishment_id_status_component_type_ex",
                table: "blood_units",
                columns: new[] { "blood_establishment_id", "status", "component_type", "expiry_date" });

            migrationBuilder.CreateIndex(
                name: "ix_blood_units_blood_request_id",
                table: "blood_units",
                column: "blood_request_id");

            migrationBuilder.CreateIndex(
                name: "ix_blood_units_donation_id",
                table: "blood_units",
                column: "donation_id");

            migrationBuilder.CreateIndex(
                name: "ix_donations_blood_establishment_id_status",
                table: "donations",
                columns: new[] { "blood_establishment_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_donations_donor_id_date",
                table: "donations",
                columns: new[] { "donor_id", "date" });

            migrationBuilder.CreateIndex(
                name: "ix_donors_blood_establishment_id",
                table: "donors",
                column: "blood_establishment_id");

            migrationBuilder.CreateIndex(
                name: "ix_donors_first_name_last_name_date_of_birth",
                table: "donors",
                columns: new[] { "first_name", "last_name", "date_of_birth" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_donors_last_name",
                table: "donors",
                column: "last_name");

            migrationBuilder.CreateIndex(
                name: "ix_hospitals_blood_establishment_id",
                table: "hospitals",
                column: "blood_establishment_id");

            migrationBuilder.CreateIndex(
                name: "ix_hospitals_code",
                table: "hospitals",
                column: "code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "blood_units");

            migrationBuilder.DropTable(
                name: "blood_requests");

            migrationBuilder.DropTable(
                name: "donations");

            migrationBuilder.DropTable(
                name: "hospitals");

            migrationBuilder.DropTable(
                name: "donors");

            migrationBuilder.DropTable(
                name: "blood_establishments");
        }
    }
}
