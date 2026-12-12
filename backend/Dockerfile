# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY TeamChat.sln ./
COPY src/TeamChat.Shared/TeamChat.Shared.csproj src/TeamChat.Shared/
COPY src/TeamChat.Contexts/TeamChat.Contexts.csproj src/TeamChat.Contexts/
COPY src/TeamChat.Infrastructure/TeamChat.Infrastructure.csproj src/TeamChat.Infrastructure/
COPY src/TeamChat.Api/TeamChat.Api.csproj src/TeamChat.Api/
RUN dotnet restore src/TeamChat.Api/TeamChat.Api.csproj
COPY src/ src/
RUN dotnet publish src/TeamChat.Api/TeamChat.Api.csproj -c Release -o /app --no-restore

# Runtime stage (listens on 8080)
FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
COPY --from=build /app .
EXPOSE 8080
ENTRYPOINT ["dotnet", "TeamChat.Api.dll"]
