using System;
using System.Net;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EnglishSchool.Modules.Identity.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "identity");

            migrationBuilder.CreateTable(
                name: "country_rules",
                schema: "identity",
                columns: table => new
                {
                    country_code = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false),
                    adult_age = table.Column<int>(type: "integer", nullable: false, defaultValue: 18),
                    is_blocked = table.Column<bool>(type: "boolean", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_country_rules", x => x.country_code);
                });

            migrationBuilder.CreateTable(
                name: "outbox_consumers",
                schema: "identity",
                columns: table => new
                {
                    message_id = table.Column<Guid>(type: "uuid", nullable: false),
                    handler_name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_consumers", x => new { x.message_id, x.handler_name });
                });

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    payload = table.Column<string>(type: "jsonb", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    last_error = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
                    next_attempt_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "roles",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    concurrency_stamp = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_roles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "users",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_user_name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    normalized_email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    email_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    password_hash = table.Column<string>(type: "text", nullable: true),
                    security_stamp = table.Column<string>(type: "text", nullable: true),
                    concurrency_stamp = table.Column<string>(type: "text", nullable: true),
                    phone_number = table.Column<string>(type: "text", nullable: true),
                    phone_number_confirmed = table.Column<bool>(type: "boolean", nullable: false),
                    two_factor_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    lockout_end = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    lockout_enabled = table.Column<bool>(type: "boolean", nullable: false),
                    access_failed_count = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_users", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "role_claims",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_type = table.Column<string>(type: "text", nullable: true),
                    claim_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_role_claims", x => x.id);
                    table.ForeignKey(
                        name: "fk_role_claims_roles_role_id",
                        column: x => x.role_id,
                        principalSchema: "identity",
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "accounts",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    holder_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    country_code = table.Column<string>(type: "character(2)", fixedLength: true, maxLength: 2, nullable: false),
                    preferred_language = table.Column<string>(type: "character varying(35)", maxLength: 35, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_accounts", x => x.id);
                    table.ForeignKey(
                        name: "fk_accounts_country_rules_country_code",
                        column: x => x.country_code,
                        principalSchema: "identity",
                        principalTable: "country_rules",
                        principalColumn: "country_code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_accounts_users_holder_user_id",
                        column: x => x.holder_user_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "user_claims",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_type = table.Column<string>(type: "text", nullable: true),
                    claim_value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_claims", x => x.id);
                    table.ForeignKey(
                        name: "fk_user_claims_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_logins",
                schema: "identity",
                columns: table => new
                {
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    provider_key = table.Column<string>(type: "text", nullable: false),
                    provider_display_name = table.Column<string>(type: "text", nullable: true),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_logins", x => new { x.login_provider, x.provider_key });
                    table.ForeignKey(
                        name: "fk_user_logins_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_roles",
                schema: "identity",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    role_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_roles", x => new { x.user_id, x.role_id });
                    table.ForeignKey(
                        name: "fk_user_roles_roles_role_id",
                        column: x => x.role_id,
                        principalSchema: "identity",
                        principalTable: "roles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_user_roles_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_tokens",
                schema: "identity",
                columns: table => new
                {
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    login_provider = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_user_tokens", x => new { x.user_id, x.login_provider, x.name });
                    table.ForeignKey(
                        name: "fk_user_tokens_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "learners",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    display_name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    birth_year = table.Column<int>(type: "integer", nullable: false),
                    sign_in_type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_learners", x => x.id);
                    table.ForeignKey(
                        name: "fk_learners_accounts_account_id",
                        column: x => x.account_id,
                        principalSchema: "identity",
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_learners_users_user_id",
                        column: x => x.user_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "consent_records",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    learner_id = table.Column<Guid>(type: "uuid", nullable: true),
                    given_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    consent_type = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    policy_version = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    given_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ip_address = table.Column<IPAddress>(type: "inet", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_consent_records", x => x.id);
                    table.ForeignKey(
                        name: "fk_consent_records_accounts_account_id",
                        column: x => x.account_id,
                        principalSchema: "identity",
                        principalTable: "accounts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_consent_records_learners_learner_id",
                        column: x => x.learner_id,
                        principalSchema: "identity",
                        principalTable: "learners",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_consent_records_users_given_by_user_id",
                        column: x => x.given_by_user_id,
                        principalSchema: "identity",
                        principalTable: "users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "identity",
                table: "country_rules",
                columns: new[] { "country_code", "adult_age" },
                values: new object[,]
                {
                    { "AD", 18 },
                    { "AE", 18 },
                    { "AF", 18 },
                    { "AG", 18 },
                    { "AI", 18 },
                    { "AL", 18 },
                    { "AM", 18 },
                    { "AO", 18 },
                    { "AQ", 18 },
                    { "AR", 18 },
                    { "AS", 18 },
                    { "AT", 18 },
                    { "AU", 18 },
                    { "AW", 18 },
                    { "AX", 18 },
                    { "AZ", 18 },
                    { "BA", 18 },
                    { "BB", 18 },
                    { "BD", 18 },
                    { "BE", 18 },
                    { "BF", 18 },
                    { "BG", 18 },
                    { "BH", 18 },
                    { "BI", 18 },
                    { "BJ", 18 },
                    { "BL", 18 },
                    { "BM", 18 },
                    { "BN", 18 },
                    { "BO", 18 },
                    { "BQ", 18 },
                    { "BR", 18 },
                    { "BS", 18 },
                    { "BT", 18 },
                    { "BV", 18 },
                    { "BW", 18 },
                    { "BY", 18 },
                    { "BZ", 18 },
                    { "CA", 18 },
                    { "CC", 18 },
                    { "CD", 18 },
                    { "CF", 18 },
                    { "CG", 18 },
                    { "CH", 18 },
                    { "CI", 18 },
                    { "CK", 18 },
                    { "CL", 18 },
                    { "CM", 18 },
                    { "CN", 18 },
                    { "CO", 18 },
                    { "CR", 18 },
                    { "CU", 18 },
                    { "CV", 18 },
                    { "CW", 18 },
                    { "CX", 18 },
                    { "CY", 18 },
                    { "CZ", 18 },
                    { "DE", 18 },
                    { "DJ", 18 },
                    { "DK", 18 },
                    { "DM", 18 },
                    { "DO", 18 },
                    { "DZ", 18 },
                    { "EC", 18 },
                    { "EE", 18 },
                    { "EG", 18 },
                    { "EH", 18 },
                    { "ER", 18 },
                    { "ES", 18 },
                    { "ET", 18 },
                    { "FI", 18 },
                    { "FJ", 18 },
                    { "FK", 18 },
                    { "FM", 18 },
                    { "FO", 18 },
                    { "FR", 18 },
                    { "GA", 18 },
                    { "GB", 18 },
                    { "GD", 18 },
                    { "GE", 18 },
                    { "GF", 18 },
                    { "GG", 18 },
                    { "GH", 18 },
                    { "GI", 18 },
                    { "GL", 18 },
                    { "GM", 18 },
                    { "GN", 18 },
                    { "GP", 18 },
                    { "GQ", 18 },
                    { "GR", 18 },
                    { "GS", 18 },
                    { "GT", 18 },
                    { "GU", 18 },
                    { "GW", 18 },
                    { "GY", 18 },
                    { "HK", 18 },
                    { "HM", 18 },
                    { "HN", 18 },
                    { "HR", 18 },
                    { "HT", 18 },
                    { "HU", 18 },
                    { "ID", 18 },
                    { "IE", 18 },
                    { "IL", 18 },
                    { "IM", 18 },
                    { "IN", 18 },
                    { "IO", 18 },
                    { "IQ", 18 },
                    { "IR", 18 },
                    { "IS", 18 },
                    { "IT", 18 },
                    { "JE", 18 },
                    { "JM", 18 },
                    { "JO", 18 },
                    { "JP", 18 },
                    { "KE", 18 },
                    { "KG", 18 },
                    { "KH", 18 },
                    { "KI", 18 },
                    { "KM", 18 },
                    { "KN", 18 },
                    { "KP", 18 },
                    { "KR", 18 },
                    { "KW", 18 },
                    { "KY", 18 },
                    { "KZ", 18 },
                    { "LA", 18 },
                    { "LB", 18 },
                    { "LC", 18 },
                    { "LI", 18 },
                    { "LK", 18 },
                    { "LR", 18 },
                    { "LS", 18 },
                    { "LT", 18 },
                    { "LU", 18 },
                    { "LV", 18 },
                    { "LY", 18 },
                    { "MA", 18 },
                    { "MC", 18 },
                    { "MD", 18 },
                    { "ME", 18 },
                    { "MF", 18 },
                    { "MG", 18 },
                    { "MH", 18 },
                    { "MK", 18 },
                    { "ML", 18 },
                    { "MM", 18 },
                    { "MN", 18 },
                    { "MO", 18 },
                    { "MP", 18 },
                    { "MQ", 18 },
                    { "MR", 18 },
                    { "MS", 18 },
                    { "MT", 18 },
                    { "MU", 18 },
                    { "MV", 18 },
                    { "MW", 18 },
                    { "MX", 18 },
                    { "MY", 18 },
                    { "MZ", 18 },
                    { "NA", 18 },
                    { "NC", 18 },
                    { "NE", 18 },
                    { "NF", 18 },
                    { "NG", 18 },
                    { "NI", 18 },
                    { "NL", 18 },
                    { "NO", 18 },
                    { "NP", 18 },
                    { "NR", 18 },
                    { "NU", 18 },
                    { "NZ", 18 },
                    { "OM", 18 },
                    { "PA", 18 },
                    { "PE", 18 },
                    { "PF", 18 },
                    { "PG", 18 },
                    { "PH", 18 },
                    { "PK", 18 },
                    { "PL", 18 },
                    { "PM", 18 },
                    { "PN", 18 },
                    { "PR", 18 },
                    { "PS", 18 },
                    { "PT", 18 },
                    { "PW", 18 },
                    { "PY", 18 },
                    { "QA", 18 },
                    { "RE", 18 },
                    { "RO", 18 },
                    { "RS", 18 },
                    { "RU", 18 },
                    { "RW", 18 },
                    { "SA", 18 },
                    { "SB", 18 },
                    { "SC", 18 },
                    { "SD", 18 },
                    { "SE", 18 },
                    { "SG", 18 },
                    { "SH", 18 },
                    { "SI", 18 },
                    { "SJ", 18 },
                    { "SK", 18 },
                    { "SL", 18 },
                    { "SM", 18 },
                    { "SN", 18 },
                    { "SO", 18 },
                    { "SR", 18 },
                    { "SS", 18 },
                    { "ST", 18 },
                    { "SV", 18 },
                    { "SX", 18 },
                    { "SY", 18 },
                    { "SZ", 18 },
                    { "TC", 18 },
                    { "TD", 18 },
                    { "TF", 18 },
                    { "TG", 18 },
                    { "TH", 18 },
                    { "TJ", 18 },
                    { "TK", 18 },
                    { "TL", 18 },
                    { "TM", 18 },
                    { "TN", 18 },
                    { "TO", 18 },
                    { "TR", 18 },
                    { "TT", 18 },
                    { "TV", 18 },
                    { "TW", 18 },
                    { "TZ", 18 },
                    { "UA", 18 },
                    { "UG", 18 },
                    { "UM", 18 },
                    { "US", 18 },
                    { "UY", 18 },
                    { "UZ", 18 },
                    { "VA", 18 },
                    { "VC", 18 },
                    { "VE", 18 },
                    { "VG", 18 },
                    { "VI", 18 },
                    { "VN", 18 },
                    { "VU", 18 },
                    { "WF", 18 },
                    { "WS", 18 },
                    { "YE", 18 },
                    { "YT", 18 },
                    { "ZA", 18 },
                    { "ZM", 18 },
                    { "ZW", 18 }
                });

            migrationBuilder.InsertData(
                schema: "identity",
                table: "roles",
                columns: new[] { "id", "concurrency_stamp", "name", "normalized_name" },
                values: new object[,]
                {
                    { new Guid("0193a000-0000-7000-8000-000000000001"), "0193a000-0000-7000-8000-000000000001", "AccountHolder", "ACCOUNTHOLDER" },
                    { new Guid("0193a000-0000-7000-8000-000000000002"), "0193a000-0000-7000-8000-000000000002", "Learner", "LEARNER" },
                    { new Guid("0193a000-0000-7000-8000-000000000003"), "0193a000-0000-7000-8000-000000000003", "Tutor", "TUTOR" },
                    { new Guid("0193a000-0000-7000-8000-000000000004"), "0193a000-0000-7000-8000-000000000004", "Admin", "ADMIN" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_accounts_country_code",
                schema: "identity",
                table: "accounts",
                column: "country_code");

            migrationBuilder.CreateIndex(
                name: "ix_accounts_holder_user_id",
                schema: "identity",
                table: "accounts",
                column: "holder_user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_consent_records_account_id",
                schema: "identity",
                table: "consent_records",
                column: "account_id");

            migrationBuilder.CreateIndex(
                name: "ix_consent_records_given_by_user_id",
                schema: "identity",
                table: "consent_records",
                column: "given_by_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_consent_records_learner_id",
                schema: "identity",
                table: "consent_records",
                column: "learner_id");

            migrationBuilder.CreateIndex(
                name: "ix_learners_account_id",
                schema: "identity",
                table: "learners",
                column: "account_id");

            migrationBuilder.CreateIndex(
                name: "ix_learners_user_id",
                schema: "identity",
                table: "learners",
                column: "user_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_pending",
                schema: "identity",
                table: "outbox_messages",
                columns: new[] { "next_attempt_at", "occurred_at" },
                filter: "processed_at IS NULL");

            migrationBuilder.CreateIndex(
                name: "ix_role_claims_role_id",
                schema: "identity",
                table: "role_claims",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                schema: "identity",
                table: "roles",
                column: "normalized_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_user_claims_user_id",
                schema: "identity",
                table: "user_claims",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_logins_user_id",
                schema: "identity",
                table: "user_logins",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_roles_role_id",
                schema: "identity",
                table: "user_roles",
                column: "role_id");

            migrationBuilder.CreateIndex(
                name: "ix_users_normalized_email",
                schema: "identity",
                table: "users",
                column: "normalized_email",
                unique: true,
                filter: "normalized_email IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                schema: "identity",
                table: "users",
                column: "normalized_user_name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "consent_records",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "outbox_consumers",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "outbox_messages",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "role_claims",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "user_claims",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "user_logins",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "user_roles",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "user_tokens",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "learners",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "roles",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "accounts",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "country_rules",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "users",
                schema: "identity");
        }
    }
}
