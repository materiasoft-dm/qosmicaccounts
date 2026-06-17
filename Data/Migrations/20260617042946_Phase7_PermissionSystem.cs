using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace QosmicAccounts.Data.Migrations
{
    /// <inheritdoc />
    public partial class Phase7_PermissionSystem : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Role",
                table: "Users");

            migrationBuilder.AddColumn<Guid>(
                name: "RoleId",
                table: "Users",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "Permissions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Key = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    Category = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    IsAssignable = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Permissions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Roles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "TEXT", maxLength: 500, nullable: true),
                    DisplayName = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    SortOrder = table.Column<int>(type: "INTEGER", nullable: false),
                    IsSystem = table.Column<bool>(type: "INTEGER", nullable: false),
                    IsActive = table.Column<bool>(type: "INTEGER", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Roles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RolePermissions",
                columns: table => new
                {
                    RoleId = table.Column<Guid>(type: "TEXT", nullable: false),
                    PermissionId = table.Column<Guid>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolePermissions", x => new { x.RoleId, x.PermissionId });
                    table.ForeignKey(
                        name: "FK_RolePermissions_Permissions_PermissionId",
                        column: x => x.PermissionId,
                        principalTable: "Permissions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_RolePermissions_Roles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "Roles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "Permissions",
                columns: new[] { "Id", "Category", "CreatedAt", "Description", "IsAssignable", "Key", "Name", "SortOrder" },
                values: new object[,]
                {
                    { new Guid("10000000-0000-0000-0000-000000000001"), "Dashboard", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5720), "View dashboard and stats", true, "dashboard.view", "View Dashboard", 1 },
                    { new Guid("20000000-0000-0000-0000-000000000001"), "Customers", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5736), "View customer list and details", true, "customers.view", "View Customers", 1 },
                    { new Guid("20000000-0000-0000-0000-000000000002"), "Customers", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5740), "Add new customers", true, "customers.create", "Create Customers", 2 },
                    { new Guid("20000000-0000-0000-0000-000000000003"), "Customers", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5744), "Edit existing customer details", true, "customers.edit", "Edit Customers", 3 },
                    { new Guid("20000000-0000-0000-0000-000000000004"), "Customers", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5747), "Archive/delete customers", true, "customers.delete", "Delete Customers", 4 },
                    { new Guid("30000000-0000-0000-0000-000000000001"), "Invoices", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5751), "View invoice list and details", true, "invoices.view", "View Invoices", 1 },
                    { new Guid("30000000-0000-0000-0000-000000000002"), "Invoices", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5767), "Create new invoices", true, "invoices.create", "Create Invoices", 2 },
                    { new Guid("30000000-0000-0000-0000-000000000003"), "Invoices", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5770), "Edit invoice details", true, "invoices.edit", "Edit Invoices", 3 },
                    { new Guid("30000000-0000-0000-0000-000000000004"), "Invoices", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5773), "Delete invoices (if not paid)", true, "invoices.delete", "Delete Invoices", 4 },
                    { new Guid("30000000-0000-0000-0000-000000000005"), "Invoices", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5781), "Mark invoices as sent", true, "invoices.send", "Send Invoices", 5 },
                    { new Guid("40000000-0000-0000-0000-000000000001"), "Payments", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5785), "View payment history", true, "payments.view", "View Payments", 1 },
                    { new Guid("40000000-0000-0000-0000-000000000002"), "Payments", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5788), "Record manual payments", true, "payments.create", "Record Payments", 2 },
                    { new Guid("40000000-0000-0000-0000-000000000003"), "Payments", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5791), "Delete recorded payments", true, "payments.delete", "Delete Payments", 3 },
                    { new Guid("40000000-0000-0000-0000-000000000004"), "Payments", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5794), "Create and manage Stripe payments", true, "payments.stripe", "Process Stripe Payments", 4 },
                    { new Guid("50000000-0000-0000-0000-000000000001"), "Reports", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5800), "Access all reports", true, "reports.view", "View Reports", 1 },
                    { new Guid("60000000-0000-0000-0000-000000000001"), "Employees", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5803), "View employee directory", true, "employees.view", "View Employees", 1 },
                    { new Guid("60000000-0000-0000-0000-000000000002"), "Employees", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5807), "Add new employees", true, "employees.create", "Create Employees", 2 },
                    { new Guid("60000000-0000-0000-0000-000000000003"), "Employees", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5881), "Edit employee details", true, "employees.edit", "Edit Employees", 3 },
                    { new Guid("60000000-0000-0000-0000-000000000004"), "Employees", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5884), "Deactivate employees", true, "employees.delete", "Delete Employees", 4 },
                    { new Guid("70000000-0000-0000-0000-000000000001"), "Settings", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5887), "Access settings page", true, "settings.view", "View Settings", 1 },
                    { new Guid("70000000-0000-0000-0000-000000000002"), "Settings", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5891), "View user list", true, "users.view", "View Users", 2 },
                    { new Guid("70000000-0000-0000-0000-000000000003"), "Settings", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5894), "Create new users", true, "users.create", "Create Users", 3 },
                    { new Guid("70000000-0000-0000-0000-000000000004"), "Settings", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5899), "Edit user details and roles", true, "users.edit", "Edit Users", 4 },
                    { new Guid("70000000-0000-0000-0000-000000000005"), "Settings", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5902), "Delete/deactivate users", true, "users.delete", "Delete Users", 5 },
                    { new Guid("80000000-0000-0000-0000-000000000001"), "Roles", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5907), "View roles list", true, "roles.view", "View Roles", 1 },
                    { new Guid("80000000-0000-0000-0000-000000000002"), "Roles", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5910), "Create new roles", true, "roles.create", "Create Roles", 2 },
                    { new Guid("80000000-0000-0000-0000-000000000003"), "Roles", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5913), "Edit roles and their permissions", true, "roles.edit", "Edit Roles", 3 },
                    { new Guid("80000000-0000-0000-0000-000000000004"), "Roles", new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5916), "Delete custom roles", true, "roles.delete", "Delete Roles", 4 }
                });

            migrationBuilder.InsertData(
                table: "Roles",
                columns: new[] { "Id", "CreatedAt", "Description", "DisplayName", "IsActive", "IsSystem", "Name", "SortOrder" },
                values: new object[,]
                {
                    { new Guid("a0000000-0000-0000-0000-000000000001"), new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5990), "Full access to all features", "Administrator", true, true, "Admin", 1 },
                    { new Guid("a0000000-0000-0000-0000-000000000002"), new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(5997), "Full view, limited management", "CEO / General Manager", true, false, "CEO-GM", 2 },
                    { new Guid("a0000000-0000-0000-0000-000000000003"), new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(6003), "View all, create/edit limited", "Secretary", true, false, "Secretary", 3 },
                    { new Guid("a0000000-0000-0000-0000-000000000004"), new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(6005), "Manage employees, view clients", "HR Manager", true, false, "HR", 4 },
                    { new Guid("a0000000-0000-0000-0000-000000000005"), new DateTime(2026, 6, 17, 4, 29, 43, 859, DateTimeKind.Utc).AddTicks(6008), "View own assigned clients only", "Agent", true, true, "Employee", 5 }
                });

            migrationBuilder.InsertData(
                table: "RolePermissions",
                columns: new[] { "PermissionId", "RoleId" },
                values: new object[,]
                {
                    { new Guid("10000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("20000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("20000000-0000-0000-0000-000000000002"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("20000000-0000-0000-0000-000000000003"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("20000000-0000-0000-0000-000000000004"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("30000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("30000000-0000-0000-0000-000000000002"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("30000000-0000-0000-0000-000000000003"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("30000000-0000-0000-0000-000000000004"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("30000000-0000-0000-0000-000000000005"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("40000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("40000000-0000-0000-0000-000000000002"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("40000000-0000-0000-0000-000000000003"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("40000000-0000-0000-0000-000000000004"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("50000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("60000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("60000000-0000-0000-0000-000000000002"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("60000000-0000-0000-0000-000000000003"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("60000000-0000-0000-0000-000000000004"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("70000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("70000000-0000-0000-0000-000000000002"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("70000000-0000-0000-0000-000000000003"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("70000000-0000-0000-0000-000000000004"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("70000000-0000-0000-0000-000000000005"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("80000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("80000000-0000-0000-0000-000000000002"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("80000000-0000-0000-0000-000000000003"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("80000000-0000-0000-0000-000000000004"), new Guid("a0000000-0000-0000-0000-000000000001") },
                    { new Guid("10000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000002") },
                    { new Guid("20000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000002") },
                    { new Guid("20000000-0000-0000-0000-000000000002"), new Guid("a0000000-0000-0000-0000-000000000002") },
                    { new Guid("30000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000002") },
                    { new Guid("30000000-0000-0000-0000-000000000002"), new Guid("a0000000-0000-0000-0000-000000000002") },
                    { new Guid("40000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000002") },
                    { new Guid("40000000-0000-0000-0000-000000000002"), new Guid("a0000000-0000-0000-0000-000000000002") },
                    { new Guid("50000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000002") },
                    { new Guid("60000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000002") },
                    { new Guid("10000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000003") },
                    { new Guid("20000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000003") },
                    { new Guid("20000000-0000-0000-0000-000000000002"), new Guid("a0000000-0000-0000-0000-000000000003") },
                    { new Guid("30000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000003") },
                    { new Guid("30000000-0000-0000-0000-000000000002"), new Guid("a0000000-0000-0000-0000-000000000003") },
                    { new Guid("40000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000003") },
                    { new Guid("40000000-0000-0000-0000-000000000002"), new Guid("a0000000-0000-0000-0000-000000000003") },
                    { new Guid("10000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000004") },
                    { new Guid("20000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000004") },
                    { new Guid("20000000-0000-0000-0000-000000000002"), new Guid("a0000000-0000-0000-0000-000000000004") },
                    { new Guid("30000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000004") },
                    { new Guid("40000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000004") },
                    { new Guid("50000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000004") },
                    { new Guid("60000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000004") },
                    { new Guid("60000000-0000-0000-0000-000000000002"), new Guid("a0000000-0000-0000-0000-000000000004") },
                    { new Guid("60000000-0000-0000-0000-000000000003"), new Guid("a0000000-0000-0000-0000-000000000004") },
                    { new Guid("10000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000005") },
                    { new Guid("20000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000005") },
                    { new Guid("30000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000005") },
                    { new Guid("40000000-0000-0000-0000-000000000001"), new Guid("a0000000-0000-0000-0000-000000000005") }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Users_RoleId",
                table: "Users",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_RolePermissions_PermissionId",
                table: "RolePermissions",
                column: "PermissionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Roles_RoleId",
                table: "Users",
                column: "RoleId",
                principalTable: "Roles",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Roles_RoleId",
                table: "Users");

            migrationBuilder.DropTable(
                name: "RolePermissions");

            migrationBuilder.DropTable(
                name: "Permissions");

            migrationBuilder.DropTable(
                name: "Roles");

            migrationBuilder.DropIndex(
                name: "IX_Users_RoleId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "RoleId",
                table: "Users");

            migrationBuilder.AddColumn<string>(
                name: "Role",
                table: "Users",
                type: "TEXT",
                maxLength: 50,
                nullable: false,
                defaultValue: "");
        }
    }
}
