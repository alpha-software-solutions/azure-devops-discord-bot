> [!WARNING]
> This repository is deprecated and no longer maintained here. The project has moved to [alpha-software-solutions/azure-devops-discord-bot](https://github.com/alpha-software-solutions). It remains to be open source, so feel free to report any issues and / or contribute via pull requests.

## NOTE: This was a personal project of mine that I started some time ago, but as life got busy, I stopped working on it - I decided to just publish it here in case someone may some day pick it up and perhaps finish it as I think it can come out helpful for some. I may or may not occasionally commit something here (though, unlikely).

# Azure DevOps Discord Bot

Azure DevOps Bot is a Discord bot built using .NET 11 that integrates with Azure DevOps to provide slash commands for interacting with backlog items, configuring organization links, and removing them. Additionally, the bot includes an API endpoint to send notifications about pull request creations directly to Discord channels.

## Features

### Slash Commands:
- `/tfs items <list_of_item_ids>`: Fetch and display details of specified Azure DevOps backlog items. Provide a comma or space-separated list of backlog item IDs as input.
- `/link name <organization_display_name> organization-url <URL> token <PAT>`: Link an Azure DevOps organization to the current Discord server.
- `/unlink <organization_display_name>`: Unlink the Azure DevOps organization from the Discord server.
- `/subscribe`: Allow Azure DevOps web hook subscriptions sent to `/api/notifications/*` to be processed as Discord embed messages in one or multiple text channels.

### API Endpoint(s):
- **POST /api/notifications/pulls/created**: When triggered, this endpoint sends a notification to a specified Discord channel about a newly created Azure DevOps pull request.
- **POST /api/notifications/pulls/updated**: When triggered, this endpoint sends a notification to a specified Discord channel about a pull request being updated.
- **POST /api/notifications/pulls/merged**: When triggered, this endpoint sends a notification to a specified Discord channel about a pull request being merged into its target branch.
- **POST /api/notifications/pulls/commented**: When triggered, this endpoint sends a notification to a specified Discord channel about a comment posted on a pull request.

## Getting Started

### Create the Discord bot

1. Create an application in the [Discord Developer Portal](https://discord.com/developers/applications).
2. On its **Bot** page, copy the token and enable all three **Privileged Gateway Intents** (Presence, Server Members and Message Content). Discord refuses the connection without them.
3. On the **OAuth2** page, generate an invite URL with the `bot` and `applications.commands` scopes and the **View Channels**, **Send Messages** and **Embed Links** permissions, and open it to add the bot to your server.

You also need an [Azure DevOps Personal Access Token (PAT)](https://learn.microsoft.com/en-us/azure/devops/organizations/accounts/use-personal-access-tokens-to-authenticate), which the bot asks for when you link an organization.

### Run it with Docker

The image is published for `linux/amd64` and `linux/arm64`. This is all you need to run the bot, with its data stored in a SQLite database in the `azure-discord-bot` volume:

```bash
docker run -d --name azure-devops-discord-bot --restart unless-stopped \
  -p 8080:8080 \
  -v azure-discord-bot:/app/data \
  -e Application__DiscordToken="<your Discord bot token>" \
  ghcr.io/alpha-software-solutions/azure-devops-discord-bot:latest
```

The API is then available at http://localhost:8080/swagger/, and `docker logs azure-devops-discord-bot` shows whether the bot has connected to Discord. Azure DevOps has to be able to reach the API to send notifications, so put it behind a reverse proxy with HTTPS if you want to use those.

| Variable | Default | Description |
| --- | --- | --- |
| `Application__DiscordToken` | | Discord bot token. Required. |
| `Application__ApiKey` | | Optional API key that is accepted for every server, next to each server's own key. |
| `Application__DatabaseProvider` | `SQLite` | `SQLite` or `Npgsql` (PostgreSQL). |
| `ConnectionStrings__SQLite` | `Data Source=data/azure-discord-bot.db` | Used with `SQLite`. |
| `ConnectionStrings__Npgsql` | | Used with `Npgsql`, for example `Host=db;Database=discorddb;Username=discord;Password=discord`. |

The database contains the Azure DevOps tokens you link, unencrypted, so keep it private.

### Run it with Docker Compose and PostgreSQL

1. Clone the repository:

```bash
git clone https://github.com/alpha-software-solutions/azure-devops-discord-bot.git
cd azure-devops-discord-bot
```

2. Create an `.env.override` file (the name is predefined in the `docker-compose.yml`). Only the token is required, but you can override any of the variables set in the `.env` file there:

```
APPLICATION__DISCORDTOKEN="<your Discord bot token>"

# This will expose the .NET API at port 50000, making it accessible at http://localhost:50000/
PUBLIC_BOT_PORT=50000
```

3. Start everything. Both files are passed so that the port mappings can be set:

```bash
docker compose --env-file .env --env-file .env.override up -d
```

Add `--build` to build the image from the source code instead of using the published one.

4. With the given `.env.override` example, you should now be able to access the API via http://localhost:50000/swagger/

### Development

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0), and [Docker](https://www.docker.com/) for the integration tests.

```bash
dotnet run --project src/Azure.Discord.Bot.Service -- --Application:DiscordToken="<your Discord bot token>"
dotnet test
```

Each database provider has its own migrations, so add a new one for both:

```bash
dotnet ef migrations add <Name> -s src/Azure.Discord.Bot.Service -p src/Azure.Discord.Bot.DataAccess.Sqlite -- --Application:DatabaseProvider=SQLite
dotnet ef migrations add <Name> -s src/Azure.Discord.Bot.Service -p src/Azure.Discord.Bot.DataAccess.Npgsql -- --Application:DatabaseProvider=Npgsql
```

### Usage

#### Slash Commands

1. **/link**  
Links the current Discord server with your Azure DevOps organization, allowing the bot to interact with the organization. You must have proper permissions within both Azure DevOps and Discord.

2. **/unlink**  
Use this command to remove an existing link between the current Discord server and the Azure DevOps organization.

3. **/tfs items**  
   Use this command in any Discord channel to display details of specific Azure DevOps backlog items. Example usage - this will retrieve and display details for items with IDs 123, 456, and 789:
```
/tfs items 123,456,789
```

4. **/subscribe**  
Use this command to allow an Azure DevOps web hook subscription notification to be handled by the API in order to receive a Discord notification.

#### API Webhook for Pull Request Notifications

To enable Azure DevOps to send pull request notifications to a Discord channel, follow these steps:

1. In your Azure DevOps project, navigate to **Project Settings** > **Service Hooks**.
2. Create a new web hook subscription, for example: **Pull Request Created** events.
3. Set the webhook URL to:

```
https://<your-api-server>/api/notifications/pulls/created
```

4. Run `/regenerate-api-key` in your Discord server to get its API key, and add it to the **HTTP headers** of the web hook as `X-API-Key: <key>`. Requests without a valid key are rejected.

5. Call `/subscribe` in one of your Discord text channels (you first need to have an organization linked using `/link`) and subscribe to an event type (e.g `git.pullrequest.created`).

Once a pull request is created, Azure DevOps will send an HTTP request to the given endpoint, and the Discord bot is expected to handle that by sending a notification messaged in the Discord channel specified in the `/subscribe` command

---


## Credits

This project utilizes the following open-source libraries, please star them on Github and contribute to them, if able to:
- [Bruno](https://github.com/usebruno/bruno) - An open-source IDE for exploring and testing APIs (an alternative to the likes of Postman and Insomnia).
- [Discord.NET](https://github.com/discord-net/Discord.Net): An unofficial .NET wrapper for the Discord API (https://discord.com/).
- [System.IO.Abstractions](https://github.com/TestableIO/System.IO.Abstractions): Just like System.Web.Abstractions, but for System.IO. Yay for testable IO access!
- [Swashbuckle.AspNetCore](https://github.com/domaindrivendev/Swashbuckle.AspNetCore): Swagger tools for documenting API's built on ASP.NET Core.


## Contributing

Got suggestions, found a bug or would like to contribute? If so, feel free to create issues or pull requests.
Please do make sure to:

- Follow coding standards.
- Write clear and concise commit messages.
- Add tests if containing more complex logic (e.g multiple event types handled by a single endpoint).

---

## License

This project is licensed under the MIT License. See the [LICENSE](LICENSE) file for details.
