#!/usr/bin/env bash
# Genera la migración inicial de EF Core. Ejecutar desde la raíz del repo,
# con el SDK de .NET instalado localmente (no corre dentro de Docker).
#
# Requiere la herramienta dotnet-ef instalada globalmente:
#   dotnet tool install --global dotnet-ef
#
# Requiere también tener appsettings.Development.json con una ConnectionString
# válida (no hace falta que Postgres esté corriendo para CREAR la migración,
# pero sí para aplicarla con --apply o con la migración automática de Program.cs).

set -e

dotnet ef migrations add InitialCreate \
  --project src/MercadoPagoTracker.Infrastructure \
  --startup-project src/MercadoPagoTracker.Api \
  --output-dir Persistence/Migrations

echo "Migración 'InitialCreate' generada en src/MercadoPagoTracker.Infrastructure/Persistence/Migrations"
echo "Se aplicará automáticamente al arrancar la Api (ver Program.cs -> db.Database.MigrateAsync())."
