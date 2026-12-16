using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace AydoganERP.Tests.Integration;

[CollectionDefinition(Name)]
public class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}

/// <summary>
/// Starts PostgreSQL with the real init script and boots the real API, which applies all
/// migrations. Requires a running Docker daemon.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string SuperAdminEmail = "superadmin@test.local";
    public const string SuperAdminPassword = "Fixture-Admin-1";

    private const string AdminPassword = "fixture-admin";
    private const string JwtSecret = "integration_tests_only_secret_key_0123456789";

    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .WithUsername("postgres")
        .WithPassword(AdminPassword)
        .WithDatabase("postgres")
        .WithResourceMapping(new FileInfo(FindInitScript()), "/docker-entrypoint-initdb.d/")
        .Build();

    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder()
        .WithImage("rabbitmq:3.13-management")
        .WithUsername("fixture")
        .WithPassword("fixture")
        .Build();

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public string AppConnection => Connection("aydogan_app_db", "aydogan_app", "aydogan_app_dev");
    public string AppAdminConnection => Connection("aydogan_app_db", "postgres", AdminPassword);
    public string MasterAdminConnection => Connection("aydogan_master_db", "postgres", AdminPassword);

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_container.StartAsync(), _rabbitMq.StartAsync());

        // WebApplicationBuilder reads configuration before the factory can inject settings.
        Environment.SetEnvironmentVariable("ConnectionStrings__MasterDb", Connection("aydogan_master_db", "aydogan_app", "aydogan_app_dev"));
        Environment.SetEnvironmentVariable("ConnectionStrings__MasterDbMigrations", MasterAdminConnection);
        Environment.SetEnvironmentVariable("ConnectionStrings__AppDb", AppConnection);
        Environment.SetEnvironmentVariable("ConnectionStrings__AppDbMigrations", AppAdminConnection);
        Environment.SetEnvironmentVariable("RabbitMq__Host", _rabbitMq.Hostname);
        Environment.SetEnvironmentVariable("RabbitMq__Port", _rabbitMq.GetMappedPublicPort(5672).ToString());
        Environment.SetEnvironmentVariable("RabbitMq__VirtualHost", "/");
        Environment.SetEnvironmentVariable("RabbitMq__Username", "fixture");
        Environment.SetEnvironmentVariable("RabbitMq__Password", "fixture");
        Environment.SetEnvironmentVariable("Jwt__Secret", JwtSecret);
        Environment.SetEnvironmentVariable("Encryption__ActiveKeyId", "test1");
        Environment.SetEnvironmentVariable("Encryption__Keys__test1", Convert.ToBase64String(new byte[32]));
        Environment.SetEnvironmentVariable("Seed__SuperAdminEmail", SuperAdminEmail);
        Environment.SetEnvironmentVariable("Seed__SuperAdminPassword", SuperAdminPassword);

        Factory = new WebApplicationFactory<Program>();
        Factory.CreateClient().Dispose();
    }

    public async Task DisposeAsync()
    {
        await Factory.DisposeAsync();
        await _container.DisposeAsync();
        await _rabbitMq.DisposeAsync();
    }

    public static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public static async Task<T> ScalarAsync<T>(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        return (T)(await command.ExecuteScalarAsync())!;
    }

    public static async Task WaitUntilAsync(Func<Task<bool>> condition, string description)
    {
        var deadline = DateTime.UtcNow.AddSeconds(20);
        while (DateTime.UtcNow < deadline)
        {
            if (await condition())
            {
                return;
            }

            await Task.Delay(100);
        }

        throw new TimeoutException($"Timed out waiting for: {description}");
    }

    private string Connection(string database, string username, string password)
    {
        return new NpgsqlConnectionStringBuilder
        {
            Host = _container.Hostname,
            Port = _container.GetMappedPublicPort(5432),
            Database = database,
            Username = username,
            Password = password
        }.ConnectionString;
    }

    private static string FindInitScript()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "AydoganERP.sln")))
        {
            directory = directory.Parent;
        }

        return directory == null
            ? throw new FileNotFoundException("AydoganERP.sln was not found above the test output.")
            : Path.Combine(directory.FullName, "init-scripts", "01-init.sql");
    }
}
