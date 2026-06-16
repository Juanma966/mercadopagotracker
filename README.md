# MP Income Tracker — Esqueleto inicial

Esqueleto ejecutable del MVP: backend en ASP.NET Core 10 (Clean Architecture, sin MediatR), Postgres vía EF Core, SignalR mínimo, autenticación con Identity + JWT + refresh token en cookie httpOnly, y frontend en React + Vite + shadcn/ui + TanStack Query.

## ⚠️ Importante: esto no fue compilado ni ejecutado

Este código se generó como texto, sin acceso a un SDK de .NET ni a Node en este entorno para correr `dotnet build` / `npm install` y verificarlo en ejecución. Es un punto de partida sólido y coherente con el diseño que fuimos armando, pero hay que tratarlo como "primer borrador a compilar", no como código ya probado. Lo más probable es que aparezcan errores menores de compilación (algún using faltante, alguna versión de paquete NuGet que no exista exactamente así) que se resuelven rápido al correr `dotnet build` por primera vez.

## Estructura

```
MercadoPagoTracker.sln
src/
  MercadoPagoTracker.Domain/         → Entidades, Value Objects, Domain Events. Sin dependencias externas.
  MercadoPagoTracker.Application/    → Servicios de caso de uso (sin MediatR), Ports (interfaces), DTOs.
  MercadoPagoTracker.Infrastructure/ → EF Core + Postgres, cliente MP, SignalR, Outbox worker, Identity, JWT.
  MercadoPagoTracker.Api/            → Minimal API: Program.cs, Endpoints, Auth.
tests/
  MercadoPagoTracker.Domain.Tests/       → Tests del Aggregate Transaccion (reglas de negocio).
  MercadoPagoTracker.Application.Tests/  → Tests de PaymentNotificationProcessor con mocks.
frontend/                            → React + Vite + TypeScript + Tailwind + shadcn-style components.
docker-compose.yml                   → postgres, pgadmin, api, frontend.
```

## Primeros pasos para levantar esto localmente

### 1. Backend (.NET)

```bash
# Restaurar paquetes y verificar que compila
dotnet restore
dotnet build

# Crear la migración inicial de EF Core (requiere dotnet-ef instalado)
dotnet tool install --global dotnet-ef
./scripts/generar-migracion-inicial.sh

# Configurar appsettings.Development.json en src/MercadoPagoTracker.Api
# con tu connection string real de Postgres local, o levantar Postgres
# primero con: docker compose up -d postgres

# Correr la Api (aplica migraciones automáticamente al arrancar)
dotnet run --project src/MercadoPagoTracker.Api
```

### 2. Frontend (React)

```bash
cd frontend
npm install
npm run dev
```

Crear `frontend/.env.local` (o configurar la variable de entorno) con:
```
VITE_API_URL=http://localhost:5000
```

### 3. Todo junto con Docker Compose

```bash
cp .env.example .env
# Editar .env con valores reales (especialmente JWT__SIGNINGKEY y las credenciales de Postgres)

docker compose up --build
```

La Api queda en `http://localhost:5000`, el frontend en `http://localhost:5173`, pgAdmin en `http://localhost:5050`.

### 4. Cargar la cuenta de Mercado Pago (manual, MVP)

No hay UI todavía para esto. Por ahora, insertar directamente en la tabla `cuentas_mercado_pago` (o agregar un endpoint admin simple) con el Access Token de producción del cliente, ya pasado por `ITokenProtector.Protect(...)` antes de guardarlo. El `WebhookSecret` es el que Mercado Pago muestra en el panel de configuración de Webhooks de la aplicación del cliente.

## Qué falta para que esto sea un MVP completo y funcional

Compilar y corregir los errores que aparezcan (esperable en un primer borrador de este tamaño). Verificar las versiones exactas de los paquetes NuGet contra lo disponible en el momento de restaurar (.NET 10 es reciente; si algún paquete todavía no tiene versión estable para net10.0, bajar esos proyectos a net9.0 es el ajuste más simple). Crear un endpoint o script simple para cargar la primera `CuentaMercadoPago` sin tocar la base a mano. Probar el flujo end-to-end con el modo sandbox/test de Mercado Pago antes de pasar a producción. Configurar un dominio público con HTTPS para que Mercado Pago pueda alcanzar el endpoint del webhook (no funciona contra `localhost`; se puede usar ngrok para probar en desarrollo).
