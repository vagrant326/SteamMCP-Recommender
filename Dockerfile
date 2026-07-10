FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src

COPY SteamMCP.slnx ./
COPY SteamMCP.Domain/SteamMCP.Domain.csproj SteamMCP.Domain/
COPY SteamMCP.Application/SteamMCP.Application.csproj SteamMCP.Application/
COPY SteamMCP.Infrastructure.Steam/SteamMCP.Infrastructure.Steam.csproj SteamMCP.Infrastructure.Steam/
COPY SteamMCP.Host.Stdio/SteamMCP.Host.Stdio.csproj SteamMCP.Host.Stdio/

RUN dotnet restore SteamMCP.Host.Stdio/SteamMCP.Host.Stdio.csproj

COPY . .

RUN dotnet publish SteamMCP.Host.Stdio/SteamMCP.Host.Stdio.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/runtime:10.0-alpine AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "SteamMCP.Host.Stdio.dll"]