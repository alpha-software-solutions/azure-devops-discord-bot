# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080


# This stage is used to build the service project. It runs on the build machine's own architecture and cross-compiles for TARGETARCH.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG BUILD_CONFIGURATION=Release
ARG TARGETARCH
WORKDIR /src
COPY ["src/Azure.Discord.Bot.Service/Azure.Discord.Bot.Service.csproj", "src/Azure.Discord.Bot.Service/"]
COPY ["src/Azure.Discord.Bot.DataAccess.Npgsql/Azure.Discord.Bot.DataAccess.Npgsql.csproj", "src/Azure.Discord.Bot.DataAccess.Npgsql/"]
COPY ["src/Azure.Discord.Bot.DataAccess/Azure.Discord.Bot.DataAccess.csproj", "src/Azure.Discord.Bot.DataAccess/"]
COPY ["src/Azure.Discord.Bot.Models/Azure.Discord.Bot.Models.csproj", "src/Azure.Discord.Bot.Models/"]
COPY ["src/Azure.Discord.Bot.DataAccess.Sqlite/Azure.Discord.Bot.DataAccess.Sqlite.csproj", "src/Azure.Discord.Bot.DataAccess.Sqlite/"]
RUN dotnet restore "./src/Azure.Discord.Bot.Service/Azure.Discord.Bot.Service.csproj" -a $TARGETARCH
COPY . .
WORKDIR "/src/src/Azure.Discord.Bot.Service"

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
ARG TARGETARCH
RUN dotnet publish "./Azure.Discord.Bot.Service.csproj" -c $BUILD_CONFIGURATION -a $TARGETARCH --no-restore --no-self-contained -o /app/publish /p:UseAppHost=false
RUN mkdir /app/data

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
# The SQLite database lives here by default
COPY --from=publish --chown=$APP_UID /app/data ./data
VOLUME /app/data
ENTRYPOINT ["dotnet", "Azure.Discord.Bot.Service.dll"]
