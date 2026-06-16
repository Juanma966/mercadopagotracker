FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiamos primero solo los .csproj para aprovechar el cache de capas de Docker:
# si solo cambia código fuente, no se vuelve a hacer "dotnet restore".
COPY ["src/MercadoPagoTracker.Domain/MercadoPagoTracker.Domain.csproj", "src/MercadoPagoTracker.Domain/"]
COPY ["src/MercadoPagoTracker.Application/MercadoPagoTracker.Application.csproj", "src/MercadoPagoTracker.Application/"]
COPY ["src/MercadoPagoTracker.Infrastructure/MercadoPagoTracker.Infrastructure.csproj", "src/MercadoPagoTracker.Infrastructure/"]
COPY ["src/MercadoPagoTracker.Api/MercadoPagoTracker.Api.csproj", "src/MercadoPagoTracker.Api/"]

RUN dotnet restore "src/MercadoPagoTracker.Api/MercadoPagoTracker.Api.csproj"

COPY . .

WORKDIR /src/src/MercadoPagoTracker.Api
RUN dotnet publish "MercadoPagoTracker.Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# curl es necesario para que el healthcheck del docker-compose funcione
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

EXPOSE 8080
ENTRYPOINT ["dotnet", "MercadoPagoTracker.Api.dll"]
