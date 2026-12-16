using Azure.Discord.Bot.Service;
using Azure.Discord.Bot.Service.Workers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;

namespace Azure.Discord.Bot.Integration.Tests;

/// <summary>
/// Runs the API against a real database, without connecting to Discord.
/// </summary>
/// <remarks>
/// One factory (and so one database) is created per test class, not per test method.
/// </remarks>
public abstract class DiscordFactory : WebApplicationFactory<IProgram>, IAsyncLifetime
{
	protected abstract string DatabaseProvider { get; }

	protected abstract string ConnectionString { get; }

	public virtual ValueTask InitializeAsync() => ValueTask.CompletedTask;

	protected override void ConfigureWebHost(IWebHostBuilder builder)
	{
		// Program.cs reads the provider while it is still building the host. UseSetting values are
		// available by then, the ones added in ConfigureAppConfiguration are not.
		builder.UseSetting("Application:DatabaseProvider", DatabaseProvider);
		builder.UseSetting($"ConnectionStrings:{DatabaseProvider}", ConnectionString);

		builder.ConfigureTestServices(services =>
		{
			services.Remove(services.Single(x => x.ImplementationType == typeof(DiscordWorker)));
		});
	}
}

public sealed class SqliteDiscordFactory : DiscordFactory
{
	private readonly string _directory = Path.Combine(Path.GetTempPath(), $"azure-discord-bot-{Guid.NewGuid():N}");

	protected override string DatabaseProvider => "SQLite";

	protected override string ConnectionString => $"Data Source={Path.Combine(_directory, "test.db")};Pooling=False";

	public override async ValueTask DisposeAsync()
	{
		await base.DisposeAsync();
		if (Directory.Exists(_directory))
		{
			Directory.Delete(_directory, recursive: true);
		}
	}
}

public sealed class NpgsqlDiscordFactory : DiscordFactory
{
	private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder("postgres:19-alpine").Build();

	protected override string DatabaseProvider => "Npgsql";

	protected override string ConnectionString => _dbContainer.GetConnectionString();

	public override async ValueTask InitializeAsync() => await _dbContainer.StartAsync();

	public override async ValueTask DisposeAsync()
	{
		await base.DisposeAsync();
		await _dbContainer.DisposeAsync();
	}
}
