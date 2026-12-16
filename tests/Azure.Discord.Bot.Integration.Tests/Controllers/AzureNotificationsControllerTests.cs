using Azure.Discord.Bot.DataAccess;
using Azure.Discord.Bot.Models;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;

namespace Azure.Discord.Bot.Integration.Tests.Controllers;

/// <summary>
/// Starting the app runs the migrations, so every test here covers those as well.
/// </summary>
[Trait("Category", "IntegrationTest")]
public abstract class AzureNotificationsControllerTests(DiscordFactory factory)
{
	private const string _createdUrl = "api/notifications/pulls/created";
	private const string _eventType = "git.pullrequest.created";

	[Fact]
	public async Task Request_without_an_api_key_is_unauthorized()
	{
		using var client = factory.CreateClient();

		using var response = await client.PostAsync(_createdUrl, JsonContent.Create(new { }), TestContext.Current.CancellationToken);

		Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
	}

	[Fact]
	public async Task Request_with_an_unknown_api_key_is_unauthorized()
	{
		using var client = factory.CreateClient();
		client.DefaultRequestHeaders.Add("X-API-Key", "unknown");

		using var response = await client.PostAsync(_createdUrl, JsonContent.Create(new { }), TestContext.Current.CancellationToken);

		Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
	}

	// No channel is found without a Discord connection, so a matching subscription ends in 200 with nothing
	// sent, while one that is filtered out ends in 204.
	[Theory]
	[InlineData("Reviewer Two", HttpStatusCode.OK)]
	[InlineData("Somebody Else", HttpStatusCode.NoContent)]
	public async Task Subscription_is_filtered_by_reviewer(string reviewer, HttpStatusCode expected)
	{
		var server = await AddSubscribedServerAsync(["Reviewer One", "Reviewer Two"]);
		using var client = factory.CreateClient();
		client.DefaultRequestHeaders.Add("X-API-Key", server.Key);

		using var response = await client.PostAsync(_createdUrl, JsonContent.Create(new
		{
			subscriptionId = "subscription",
			id = "notification",
			eventType = _eventType,
			publisherId = "tfs",
			resource = new
			{
				sourceRefName = "refs/heads/feature",
				targetRefName = "refs/heads/master",
				reviewers = new[] { new { displayName = reviewer } },
			},
			resourceContainers = new
			{
				account = new { baseUrl = server.LinkedOrganizations[0].OrganizationUrl },
			},
		}), TestContext.Current.CancellationToken);

		Assert.Equal(expected, response.StatusCode);
	}

	[Fact]
	public async Task Swagger_document_is_generated()
	{
		using var client = factory.CreateClient();

		var document = await client.GetStringAsync("swagger/v1/swagger.json", TestContext.Current.CancellationToken);

		Assert.Contains($"/{_createdUrl}", document);
	}

	private async Task<Server> AddSubscribedServerAsync(string[] reviewerNames)
	{
		await using var scope = factory.Services.CreateAsyncScope();
		var context = scope.ServiceProvider.GetRequiredService<DiscordDbContext>();

		var server = new Server
		{
			Id = (ulong)Random.Shared.NextInt64(),
			Alias = "Test server",
			Key = Guid.NewGuid().ToString(),
			LinkedOrganizations =
			[
				new()
				{
					DisplayName = "Test organization",
					OrganizationUrl = $"https://dev.azure.com/{Guid.NewGuid()}/",
					Subscriptions =
					[
						new()
						{
							Id = Guid.NewGuid().ToString(),
							ChannelId = (ulong)Random.Shared.NextInt64(),
							EventType = _eventType,
							Filter = new() { ReviewerNames = reviewerNames },
						},
					],
				},
			],
		};
		context.Servers.Add(server);
		await context.SaveChangesAsync(TestContext.Current.CancellationToken);

		return server;
	}
}

public sealed class SqliteAzureNotificationsControllerTests(SqliteDiscordFactory factory)
	: AzureNotificationsControllerTests(factory), IClassFixture<SqliteDiscordFactory>;

public sealed class NpgsqlAzureNotificationsControllerTests(NpgsqlDiscordFactory factory)
	: AzureNotificationsControllerTests(factory), IClassFixture<NpgsqlDiscordFactory>;
