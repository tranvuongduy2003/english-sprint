using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnglishSprint.Infrastructure.Migrations;

/// <inheritdoc />
public partial class AddUsernames : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "username",
            schema: "app",
            table: "users",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.Sql(
            """
            UPDATE app.users
            SET username = CASE id
                WHEN 'd4ce6f45-e660-487b-84f8-c5b316f3ccde' THEN 'admin'
                WHEN '67f7f0f7-5148-4d16-8977-066756b82c3a' THEN 'user'
                ELSE 'account-' || account_id::text
            END;
            """);

        migrationBuilder.AlterColumn<string>(
            name: "username",
            schema: "app",
            table: "users",
            type: "character varying(64)",
            maxLength: 64,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(64)",
            oldMaxLength: 64,
            oldNullable: true);

        migrationBuilder.CreateIndex(
            name: "ux_users_username",
            schema: "app",
            table: "users",
            column: "username",
            unique: true);

        migrationBuilder.AddCheckConstraint(
            name: "ck_users_username",
            schema: "app",
            table: "users",
            sql: "username COLLATE \"C\" ~ '^[a-z0-9][a-z0-9._-]{0,63}$'");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ux_users_username",
            schema: "app",
            table: "users");

        migrationBuilder.DropCheckConstraint(
            name: "ck_users_username",
            schema: "app",
            table: "users");

        migrationBuilder.DropColumn(
            name: "username",
            schema: "app",
            table: "users");
    }
}
