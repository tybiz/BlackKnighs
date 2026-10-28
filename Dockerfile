# ---- Build ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app

COPY global.json Directory.Build.props ./
COPY src/BlackKnights.Core/BlackKnights.Core.csproj                     src/BlackKnights.Core/
COPY src/BlackKnights.Contracts/BlackKnights.Contracts.csproj           src/BlackKnights.Contracts/
COPY src/BlackKnights.Domain/BlackKnights.Domain.csproj                 src/BlackKnights.Domain/
COPY src/BlackKnights.Application/BlackKnights.Application.csproj       src/BlackKnights.Application/
COPY src/BlackKnights.Infrastructure/BlackKnights.Infrastructure.csproj src/BlackKnights.Infrastructure/
COPY src/BlackKnights.Api/BlackKnights.Api.csproj                       src/BlackKnights.Api/
RUN dotnet restore src/BlackKnights.Api/BlackKnights.Api.csproj

COPY src/ src/
COPY content/ content/
RUN dotnet publish src/BlackKnights.Api/BlackKnights.Api.csproj -c Release -o /out --no-restore

# ---- Runtime ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /out .

EXPOSE 8080
ENTRYPOINT ["dotnet", "BlackKnights.Api.dll"]
