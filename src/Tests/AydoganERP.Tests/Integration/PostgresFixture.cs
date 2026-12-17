using AydoganERP.Tests.EInvoice;
using AydoganERP.Tests.EInvoice.Bien;
using EInvoice.Integrators.Bien;
using EInvoice.Integrators.MySoft;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace AydoganERP.Tests.Integration;

[CollectionDefinition(Name)]
public class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}

/// <summary>
/// Runs the real API against the PostgreSQL and RabbitMQ that are already running; it never starts containers.
/// Each run gets its own databases and virtual host, created from the real init script and removed afterwards,
/// so the server's other data is never touched. The servers are those of appsettings.Development.json.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string SuperAdminEmail = "superadmin@test.local";
    public const string SuperAdminPassword = "Fixture-Admin-1";

    private const string TestPrefix = "aydogan_test_";
    private const string JwtSecret = "integration_tests_only_secret_key_0123456789";

    private readonly string _runId = TestPrefix + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + "_" + Guid.NewGuid().ToString("N")[..6];
    private NpgsqlConnectionStringBuilder _server = null!;
    private RabbitMqServer _rabbitMq = null!;

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    /// <summary>MySoft as the API sees it: every MySoft call of the test host goes here.</summary>
    public FakeMySoftServer MySoft { get; } = new();

    /// <summary>Bien as the API sees it.</summary>
    public FakeBienServer Bien { get; } = new();

    private string MasterDatabase => _runId + "_master";
    private string AppDatabase => _runId + "_app";

    public string AppConnection => Connection(AppDatabase, "aydogan_app", "aydogan_app_dev");
    public string AppAdminConnection => Connection(AppDatabase, _server.Username!, _server.Password!);
    public string MasterAdminConnection => Connection(MasterDatabase, _server.Username!, _server.Password!);

    public async Task InitializeAsync()
    {
        _server = new NpgsqlConnectionStringBuilder(RunningServices.PostgresAdminConnection());
        _rabbitMq = RabbitMqServer.FromSettings();

        await DropLeftoversAsync();
        await CreateDatabasesAsync();
        await _rabbitMq.CreateVirtualHostAsync(_runId);

        // WebApplicationBuilder reads configuration before the factory can inject settings.
        Environment.SetEnvironmentVariable("ConnectionStrings__MasterDb", Connection(MasterDatabase, "aydogan_app", "aydogan_app_dev"));
        Environment.SetEnvironmentVariable("ConnectionStrings__MasterDbMigrations", MasterAdminConnection);
        Environment.SetEnvironmentVariable("ConnectionStrings__AppDb", AppConnection);
        Environment.SetEnvironmentVariable("ConnectionStrings__AppDbMigrations", AppAdminConnection);
        Environment.SetEnvironmentVariable("RabbitMq__Host", _rabbitMq.Host);
        Environment.SetEnvironmentVariable("RabbitMq__Port", _rabbitMq.Port.ToString());
        Environment.SetEnvironmentVariable("RabbitMq__VirtualHost", _runId);
        Environment.SetEnvironmentVariable("RabbitMq__Username", _rabbitMq.Username);
        Environment.SetEnvironmentVariable("RabbitMq__Password", _rabbitMq.Password);
        Environment.SetEnvironmentVariable("Jwt__Secret", JwtSecret);
        Environment.SetEnvironmentVariable("Encryption__ActiveKeyId", "test1");
        Environment.SetEnvironmentVariable("Encryption__Keys__test1", Convert.ToBase64String(new byte[32]));
        Environment.SetEnvironmentVariable("Seed__SuperAdminEmail", SuperAdminEmail);
        Environment.SetEnvironmentVariable("Seed__SuperAdminPassword", SuperAdminPassword);
        Environment.SetEnvironmentVariable("EInvoice__Dispatcher__IdleDelay", "00:00:00.200");
        Environment.SetEnvironmentVariable("EInvoice__Inbox__IdleDelay", "00:00:00.300");

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.AddHttpClient(MySoftIntegrator.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => MySoft);
            services.AddHttpClient(BienIntegrator.HttpClientName).ConfigurePrimaryHttpMessageHandler(() => Bien);
        }));
        Factory.CreateClient().Dispose();
    }

    public async Task DisposeAsync()
    {
        if (Factory != null)
        {
            await Factory.DisposeAsync();
        }

        NpgsqlConnection.ClearAllPools();
        await ExecuteAsync(Connection("postgres", _server.Username!, _server.Password!),
            $"DROP DATABASE IF EXISTS \"{MasterDatabase}\" WITH (FORCE); DROP DATABASE IF EXISTS \"{AppDatabase}\" WITH (FORCE);");
        await _rabbitMq.DeleteVirtualHostAsync(_runId);
    }

    /// <summary>Runs the init script with this run's database names. The role is shared and created only once.</summary>
    private async Task CreateDatabasesAsync()
    {
        var script = StripComments(await File.ReadAllTextAsync(FindInitScript()))
            .Replace("aydogan_master_db", MasterDatabase)
            .Replace("aydogan_app_db", AppDatabase);

        // Statements before the first \c run on the server's maintenance database.
        var sections = script.Split("\\c ");
        for (var i = 0; i < sections.Length; i++)
        {
            var database = "postgres";
            var sql = sections[i];
            if (i > 0)
            {
                var end = sql.IndexOf(';');
                database = sql[..end].Trim();
                sql = sql[(end + 1)..];
            }

            foreach (var statement in sql.Split(';').Select(st => st.Trim()).Where(st => st.Length > 0))
            {
                if (statement.StartsWith("CREATE ROLE aydogan_app", StringComparison.OrdinalIgnoreCase)
                    && await ScalarAsync<long>(Connection(database, _server.Username!, _server.Password!),
                        "SELECT count(*) FROM pg_roles WHERE rolname = 'aydogan_app'") > 0)
                {
                    continue;
                }

                await ExecuteAsync(Connection(database, _server.Username!, _server.Password!), statement);
            }
        }
    }

    /// <summary>A run that was killed leaves its databases and virtual host behind.</summary>
    private async Task DropLeftoversAsync()
    {
        var admin = Connection("postgres", _server.Username!, _server.Password!);
        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        var leftovers = new List<string>();
        await using (var command = new NpgsqlCommand($"SELECT datname FROM pg_database WHERE datname LIKE '{TestPrefix}%'", connection))
        await using (var reader = await command.ExecuteReaderAsync())
        {
            while (await reader.ReadAsync())
            {
                leftovers.Add(reader.GetString(0));
            }
        }

        foreach (var name in leftovers)
        {
            await using var drop = new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{name}\" WITH (FORCE)", connection);
            await drop.ExecuteNonQueryAsync();
        }

        await _rabbitMq.DeleteVirtualHostsStartingWithAsync(TestPrefix);
    }

    private static string StripComments(string sql) =>
        string.Join('\n', sql.Split('\n').Where(line => !line.TrimStart().StartsWith("--"))).Trim();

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
            Host = _server.Host,
            Port = _server.Port,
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
