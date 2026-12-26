using AydoganERP.WebAPI.Extensions;

namespace AydoganERP.Tests;

public class RuntimeRoleGrantTests
{
    [Fact]
    public void ShouldGrantRuntimeRole_ReturnsTrue_WhenRuntimeDiffersFromMigration()
    {
        var result = DatabaseMigrationExtensions.ShouldGrantRuntimeRole(
            "Host=db;Database=app;Username=postgres;Password=secret",
            "Host=db;Database=app;Username=aydogan_app;Password=secret",
            out var runtimeRole
        );

        Assert.True(result);
        Assert.Equal("aydogan_app", runtimeRole);
    }

    [Theory]
    [InlineData("Host=db;Database=app;Username=postgres", "")]
    [InlineData("Host=db;Database=app;Username=postgres", "Host=db;Database=app")]
    [InlineData("Host=db;Database=app;Username=aydogan_app", "Host=db;Database=app;Username=aydogan_app")]
    public void ShouldGrantRuntimeRole_ReturnsFalse_WhenEmptyOrSameRole(string migrationsConn, string runtimeConn)
    {
        var result = DatabaseMigrationExtensions.ShouldGrantRuntimeRole(migrationsConn, runtimeConn, out var runtimeRole);

        Assert.False(result);
        Assert.Equal(string.Empty, runtimeRole);
    }

    [Fact]
    public void ShouldGrantRuntimeRole_ReturnsTrue_WhenMigrationUsernameMissingAndRuntimeSet()
    {
        var result = DatabaseMigrationExtensions.ShouldGrantRuntimeRole(
            "",
            "Host=db;Database=app;Username=aydogan_app",
            out var runtimeRole
        );

        Assert.True(result);
        Assert.Equal("aydogan_app", runtimeRole);
    }

    [Theory]
    [InlineData("aydogan_app", "\"aydogan_app\"")]
    [InlineData("_app_role_1", "\"_app_role_1\"")]
    [InlineData("role$name", "\"role$name\"")]
    public void QuoteAndValidateIdentifier_AcceptsValidPostgreSqlIdentifiers(string input, string expected)
    {
        Assert.Equal(expected, DatabaseMigrationExtensions.QuoteAndValidateIdentifier(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1starts_with_digit")]
    [InlineData("app; DROP TABLE users; --")]
    [InlineData("app\"role")]
    [InlineData("app role")]
    [InlineData("app-role")]
    public void QuoteAndValidateIdentifier_RejectsUnsafeOrInvalidIdentifiers(string input)
    {
        Assert.Throws<ArgumentException>(() => DatabaseMigrationExtensions.QuoteAndValidateIdentifier(input));
    }

    [Fact]
    public void BuildRuntimeGrantsSql_EmitsIdempotentGrantsAndDefaultPrivilegesForAllAppDbSchemas()
    {
        var sql = DatabaseMigrationExtensions.BuildRuntimeGrantsSql("aydogan_app", DatabaseMigrationExtensions.AppDbSchemas);

        string[] expectedSchemas =
        [
            "idempotency",
            "finance",
            "inventory",
            "customers",
            "company_settings",
            "shared",
            "einvoice",
            "system"
        ];

        foreach (var schema in expectedSchemas)
        {
            Assert.Contains($"GRANT USAGE ON SCHEMA \"{schema}\" TO \"aydogan_app\";", sql, StringComparison.Ordinal);
            Assert.Contains(
                $"GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA \"{schema}\" TO \"aydogan_app\";",
                sql,
                StringComparison.Ordinal
            );
            Assert.Contains(
                $"GRANT USAGE, SELECT ON ALL SEQUENCES IN SCHEMA \"{schema}\" TO \"aydogan_app\";",
                sql,
                StringComparison.Ordinal
            );
            Assert.Contains(
                $"ALTER DEFAULT PRIVILEGES IN SCHEMA \"{schema}\" GRANT SELECT, INSERT, UPDATE, DELETE ON TABLES TO \"aydogan_app\";",
                sql,
                StringComparison.Ordinal
            );
            Assert.Contains(
                $"ALTER DEFAULT PRIVILEGES IN SCHEMA \"{schema}\" GRANT USAGE, SELECT ON SEQUENCES TO \"aydogan_app\";",
                sql,
                StringComparison.Ordinal
            );
        }
    }
}
