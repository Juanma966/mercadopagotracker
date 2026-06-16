# Contexto del proyecto — MP Income Tracker

> Última actualización: 2026-06-16. Este archivo describe el estado real y verificado
> del proyecto (no aspiracional). Si algo de acá queda desactualizado, confiar en el
> código y corregir este archivo.

## Qué es

Backend ASP.NET Core (Clean Architecture, sin MediatR) + Postgres vía EF Core, para
trackear ingresos de Mercado Pago vía webhooks, con un subtotal consultable y
notificaciones en tiempo real por SignalR. Auth con ASP.NET Identity + JWT (access
token corto) + refresh token en cookie httpOnly. Frontend en React + Vite + TanStack
Query (existe en `frontend/`, todavía no probado en este entorno).

## Estructura

```
MercadoPagoTracker.sln
src/
  MercadoPagoTracker.Domain/         → Aggregates (Transaccion, CuentaMercadoPago), Value Objects (Dinero,
                                        MercadoPagoPaymentId, EstadoTransaccion), Domain Events. Sin dependencias externas.
  MercadoPagoTracker.Application/    → Casos de uso (PaymentNotificationProcessor, IncomeQueryService), Ports, DTOs.
  MercadoPagoTracker.Infrastructure/ → AppDbContext (EF Core + Postgres + snake_case), Identity, JWT, cliente MP,
                                        SignalR, Outbox worker (BackgroundService con polling cada 5s).
  MercadoPagoTracker.Api/            → Minimal API: Program.cs, Endpoints (Auth, Webhooks, Income), Auth (JWT setup).
tests/
  MercadoPagoTracker.Domain.Tests/       → 5 tests, reglas de negocio de Transaccion. Pasando.
  MercadoPagoTracker.Application.Tests/  → 4 tests, PaymentNotificationProcessor con mocks. Pasando.
frontend/                            → React + Vite + TS + Tailwind. node_modules NO instalado todavía.
docker-compose.yml                   → postgres, pgadmin, api, frontend. NO usado hoy (ver "Postgres" abajo).
```

## Estado de la infraestructura local (Windows)

- **Postgres**: NO es el de `docker-compose.yml` (Docker Desktop ni está corriendo).
  Es un **Postgres nativo instalado en `C:\Program Files\PostgreSQL\16`**, corriendo
  como servicio de Windows en el puerto 5432.
- Rol `mp_user` (password `changeme`) y base `mp_tracker` ya creados a mano con
  `psql` (no hay script todavía — ver Roadmap).
- Migraciones aplicadas: `InitialCreate` + `AddIdentityTables`. Tablas existentes:
  `transacciones`, `cuentas_mercado_pago`, `outbox_events`, `refresh_tokens`,
  `AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`, `AspNetUserClaims`,
  `AspNetUserLogins`, `AspNetUserTokens`, `AspNetRoleClaims`, `__EFMigrationsHistory`.
- Si en algún momento se quiere usar el Postgres de Docker en vez del nativo, hay que
  liberar el puerto 5432 (parar el servicio nativo) o remapear el puerto en
  `docker-compose.yml`.
- Credenciales de dev están en
  [src/MercadoPagoTracker.Api/appsettings.Development.json](src/MercadoPagoTracker.Api/appsettings.Development.json)
  (connection string, Jwt signing key de placeholder, seed admin
  `admin@local.test` / `Admin123456!`).

## Qué se arregló hoy (16/06)

Todo esto era necesario porque el código se había generado como texto sin compilar
nunca (lo decía el propio README original).

1. `using MercadoPagoTracker.Domain.Entities` no existía → entidades viven en
   `MercadoPagoTracker.Domain.Aggregates`. Fix en
   [AppDbContext.cs](src/MercadoPagoTracker.Infrastructure/Persistence/AppDbContext.cs).
2. `ChangeTracker.Entries<Entity>()` referenciaba una clase inexistente → la clase
   base real de los aggregates es `AggregateRoot`.
3. `OnModelCreating` estaba vacío: las `IEntityTypeConfiguration<T>` ya escritas
   (`TransaccionConfiguration`, `CuentaMercadoPagoConfiguration`, etc.) nunca se
   aplicaban → causaba el error "Dinero requires a primary key". Fix:
   `modelBuilder.ApplyConfigurationsFromAssembly(...)`.
4. `AppDbContext` heredaba de `DbContext` plano en vez de
   `IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>` → las tablas de
   Identity nunca se agregaban al modelo. Requirió migración nueva
   (`AddIdentityTables`).
5. `AddIdentityCore<ApplicationUser>()` no registra `SignInManager` por defecto →
   agregado `.AddSignInManager<SignInManager<ApplicationUser>>()` en
   [DependencyInjection.cs](src/MercadoPagoTracker.Infrastructure/DependencyInjection.cs).
6. `SignInManager<TUser>` vive en el shared framework de ASP.NET Core, no en
   `Microsoft.Extensions.Identity.Stores` → agregado
   `<FrameworkReference Include="Microsoft.AspNetCore.App" />` al csproj de
   Infrastructure.
7. Rol `mp_user` y base `mp_tracker` creados en el Postgres nativo (no existían).

## Qué se verificó funcionando hoy

- `dotnet build` completo: 0 errores.
- `dotnet test`: 9/9 tests pasando (Domain + Application).
- `dotnet ef database update`: migraciones aplicadas sin error.
- API levantada en `http://localhost:5080` en modo Development.
- `GET /health` → `Healthy`.
- `POST /api/auth/login` con el admin sembrado → `200 OK` + JWT válido con rol `Admin`.

## Qué NO se probó todavía

- `POST /webhooks/mercadopago` (firma HMAC, Outbox, procesamiento async).
- `GET /api/income/subtotal`.
- `POST /api/auth/refresh` y `/api/auth/logout`.
- El hub de SignalR (`/hubs/income`).
- El frontend (nunca se corrió `npm install`).
- Todo el flujo end-to-end contra el sandbox real de Mercado Pago.

## Decisiones/cosas a tener en cuenta

- No existe forma de cargar la primera `CuentaMercadoPago` salvo insertando a mano
  en la tabla (el README original ya lo advertía). El `AccessToken` debe pasar por
  `ITokenProtector.Protect(...)` antes de guardarse.
- El refresh token se guarda en cookie con `Secure = true` y `SameSite = Strict`
  ([AuthEndpoints.cs:43-49](src/MercadoPagoTracker.Api/Endpoints/AuthEndpoints.cs#L43-L49)).
  Eso puede no llegar al browser si el frontend corre en `http://localhost:5173`
  hablando con la API en `http://localhost:5080` (cookie Secure sobre HTTP plano,
  más cross-port). Hay que probarlo cuando se conecte el frontend real.
- Mercado Pago no puede pegarle a un webhook en `localhost`; para probarlo en serio
  hace falta un túnel (ngrok o similar) con HTTPS público.
