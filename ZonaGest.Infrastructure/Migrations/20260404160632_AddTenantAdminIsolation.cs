using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ZonaGest.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTenantAdminIsolation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "TenantAdminId",
                table: "users",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TenantAdminId",
                table: "work_environments",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TenantAdminId",
                table: "task_templates",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TenantAdminId",
                table: "work_tasks",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "TenantAdminId",
                table: "occurrences",
                type: "uuid",
                nullable: true);

            // Profile: 0 = ADMIN. Dados existentes: admin = próprio Id; restantes → primeiro admin por e-mail.
            migrationBuilder.Sql("""
                UPDATE users SET "TenantAdminId" = "Id" WHERE "Profile" = 0;
                UPDATE users SET "TenantAdminId" = (SELECT u."Id" FROM users u WHERE u."Profile" = 0 ORDER BY u."Email" LIMIT 1)
                    WHERE "Profile" <> 0 AND "TenantAdminId" IS NULL;
                UPDATE work_environments SET "TenantAdminId" = (SELECT u."Id" FROM users u WHERE u."Profile" = 0 ORDER BY u."Email" LIMIT 1) WHERE "TenantAdminId" IS NULL;
                UPDATE task_templates SET "TenantAdminId" = (SELECT u."Id" FROM users u WHERE u."Profile" = 0 ORDER BY u."Email" LIMIT 1) WHERE "TenantAdminId" IS NULL;
                UPDATE work_tasks SET "TenantAdminId" = (SELECT u."Id" FROM users u WHERE u."Profile" = 0 ORDER BY u."Email" LIMIT 1) WHERE "TenantAdminId" IS NULL;
                UPDATE occurrences SET "TenantAdminId" = (SELECT u."Id" FROM users u WHERE u."Profile" = 0 ORDER BY u."Email" LIMIT 1) WHERE "TenantAdminId" IS NULL;
                """);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantAdminId",
                table: "users",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantAdminId",
                table: "work_environments",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantAdminId",
                table: "task_templates",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantAdminId",
                table: "work_tasks",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "TenantAdminId",
                table: "occurrences",
                type: "uuid",
                nullable: false,
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_work_tasks_TenantAdminId",
                table: "work_tasks",
                column: "TenantAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_work_environments_TenantAdminId",
                table: "work_environments",
                column: "TenantAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_users_TenantAdminId",
                table: "users",
                column: "TenantAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_task_templates_TenantAdminId",
                table: "task_templates",
                column: "TenantAdminId");

            migrationBuilder.CreateIndex(
                name: "IX_occurrences_TenantAdminId",
                table: "occurrences",
                column: "TenantAdminId");

            migrationBuilder.AddForeignKey(
                name: "FK_occurrences_users_TenantAdminId",
                table: "occurrences",
                column: "TenantAdminId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_task_templates_users_TenantAdminId",
                table: "task_templates",
                column: "TenantAdminId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_users_users_TenantAdminId",
                table: "users",
                column: "TenantAdminId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_work_environments_users_TenantAdminId",
                table: "work_environments",
                column: "TenantAdminId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_work_tasks_users_TenantAdminId",
                table: "work_tasks",
                column: "TenantAdminId",
                principalTable: "users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_occurrences_users_TenantAdminId",
                table: "occurrences");

            migrationBuilder.DropForeignKey(
                name: "FK_task_templates_users_TenantAdminId",
                table: "task_templates");

            migrationBuilder.DropForeignKey(
                name: "FK_users_users_TenantAdminId",
                table: "users");

            migrationBuilder.DropForeignKey(
                name: "FK_work_environments_users_TenantAdminId",
                table: "work_environments");

            migrationBuilder.DropForeignKey(
                name: "FK_work_tasks_users_TenantAdminId",
                table: "work_tasks");

            migrationBuilder.DropIndex(
                name: "IX_work_tasks_TenantAdminId",
                table: "work_tasks");

            migrationBuilder.DropIndex(
                name: "IX_work_environments_TenantAdminId",
                table: "work_environments");

            migrationBuilder.DropIndex(
                name: "IX_users_TenantAdminId",
                table: "users");

            migrationBuilder.DropIndex(
                name: "IX_task_templates_TenantAdminId",
                table: "task_templates");

            migrationBuilder.DropIndex(
                name: "IX_occurrences_TenantAdminId",
                table: "occurrences");

            migrationBuilder.DropColumn(
                name: "TenantAdminId",
                table: "work_tasks");

            migrationBuilder.DropColumn(
                name: "TenantAdminId",
                table: "work_environments");

            migrationBuilder.DropColumn(
                name: "TenantAdminId",
                table: "users");

            migrationBuilder.DropColumn(
                name: "TenantAdminId",
                table: "task_templates");

            migrationBuilder.DropColumn(
                name: "TenantAdminId",
                table: "occurrences");
        }
    }
}
