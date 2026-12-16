using Microsoft.Extensions.Configuration;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;

namespace AydoganERP.Tests.Integration;

/// <summary>
/// The servers the API is configured for in appsettings.Development.json. Tests use them as they are and never
/// start containers; each run works in its own databases and virtual host on them.
/// </summary>
internal static class RunningServices
{
    private static readonly Lazy<IConfiguration> Settings = new(() => new ConfigurationBuilder()
        .AddJsonFile(Path.Combine(FindApiFolder(), "appsettings.Development.json"))
        .Build());

    /// <summary>The migrations connection: an account that can create databases.</summary>
    public static string PostgresAdminConnection() =>
        Settings.Value.GetConnectionString("MasterDbMigrations")
        ?? throw new InvalidOperationException("ConnectionStrings:MasterDbMigrations is missing from appsettings.Development.json.");

    public static IConfigurationSection RabbitMq() => Settings.Value.GetSection("RabbitMq");

    private static string FindApiFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "AydoganERP.sln")))
        {
            directory = directory.Parent;
        }

        return directory == null
            ? throw new FileNotFoundException("AydoganERP.sln was not found above the test output.")
            : Path.Combine(directory.FullName, "src", "WebAPI", "AydoganERP.WebAPI");
    }
}

/// <summary>The running RabbitMQ, and its management API for the run's own virtual host.</summary>
internal sealed class RabbitMqServer
{
    private readonly HttpClient _management;

    private RabbitMqServer(string host, int port, int managementPort, string username, string password)
    {
        Host = host;
        Port = port;
        Username = username;
        Password = password;
        _management = new HttpClient { BaseAddress = new Uri($"http://{host}:{managementPort}/api/") };
        _management.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic",
            Convert.ToBase64String(Encoding.UTF8.GetBytes($"{username}:{password}")));
    }

    public string Host { get; }
    public int Port { get; }
    public string Username { get; }
    public string Password { get; }

    /// <summary>The management API is the plugin's default port unless RabbitMq:ManagementPort says otherwise.</summary>
    public static RabbitMqServer FromSettings()
    {
        var settings = RunningServices.RabbitMq();
        string Required(string key) => settings[key]
            ?? throw new InvalidOperationException($"RabbitMq:{key} is missing from appsettings.Development.json.");

        return new RabbitMqServer(Required("Host"), int.Parse(settings["Port"] ?? "5672"),
            int.Parse(settings["ManagementPort"] ?? "15672"), Required("Username"), Required("Password"));
    }

    public async Task CreateVirtualHostAsync(string name)
    {
        var path = Uri.EscapeDataString(name);
        (await _management.PutAsync($"vhosts/{path}", null)).EnsureSuccessStatusCode();
        (await _management.PutAsync($"permissions/{path}/{Uri.EscapeDataString(Username)}",
            JsonContent.Create(new { configure = ".*", write = ".*", read = ".*" }))).EnsureSuccessStatusCode();
    }

    public async Task DeleteVirtualHostAsync(string name) =>
        await _management.DeleteAsync($"vhosts/{Uri.EscapeDataString(name)}");

    public async Task DeleteVirtualHostsStartingWithAsync(string prefix)
    {
        var vhosts = await _management.GetFromJsonAsync<List<VirtualHost>>("vhosts") ?? [];
        foreach (var vhost in vhosts.Where(v => v.Name.StartsWith(prefix, StringComparison.Ordinal)))
        {
            await DeleteVirtualHostAsync(vhost.Name);
        }
    }

    private sealed record VirtualHost(string Name);
}
