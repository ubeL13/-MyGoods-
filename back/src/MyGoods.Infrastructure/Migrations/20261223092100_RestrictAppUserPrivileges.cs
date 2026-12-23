using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MyGoods.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RestrictAppUserPrivileges : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Init-скрипт создаёт mygoods_app до миграций, когда таблиц журнала и истории миграций ещё нет.
            // После создания таблиц ALTER DEFAULT PRIVILEGES выдал приложению лишние права — забираем их.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'mygoods_app') THEN
                        IF to_regclass('public."__EFMigrationsHistory"') IS NOT NULL THEN
                            REVOKE ALL PRIVILEGES ON TABLE public."__EFMigrationsHistory" FROM mygoods_app;
                            GRANT SELECT ON TABLE public."__EFMigrationsHistory" TO mygoods_app;
                        END IF;

                        IF to_regclass('public."AuditRecords"') IS NOT NULL THEN
                            REVOKE ALL PRIVILEGES ON TABLE public."AuditRecords" FROM mygoods_app;
                            GRANT SELECT, INSERT ON TABLE public."AuditRecords" TO mygoods_app;
                        END IF;

                        IF to_regclass('public."AuditBatches"') IS NOT NULL THEN
                            REVOKE ALL PRIVILEGES ON TABLE public."AuditBatches" FROM mygoods_app;
                            GRANT SELECT, INSERT ON TABLE public."AuditBatches" TO mygoods_app;
                        END IF;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Откат не возвращает приложению права на изменение журнала и истории миграций.
        }
    }
}
