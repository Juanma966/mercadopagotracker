# Roadmap — próximos pasos

> Ver [CONTEXT.md](CONTEXT.md) para el estado completo antes de arrancar.
> Orden sugerido: de arriba hacia abajo, cada bloque depende del anterior.

## 1. Cerrar el loop de auth completo
- [ ] Probar `POST /api/auth/refresh` y `POST /api/auth/logout` (ya están
      implementados en [AuthEndpoints.cs](src/MercadoPagoTracker.Api/Endpoints/AuthEndpoints.cs),
      solo falta probarlos como se probó `/login`).
- [ ] Decidir qué hacer con la cookie `Secure=true` del refresh token si el
      frontend (puerto 5173) y la API (puerto 5080) van a vivir en orígenes
      distintos en dev. Opciones: relajar `Secure` solo en Development, o servir
      todo detrás de un proxy/mismo origen.

## 2. Levantar el frontend
- [ ] `cd frontend && npm install && npm run dev`.
- [ ] Crear `frontend/.env.local` con `VITE_API_URL=http://localhost:5080`
      (ojo: hoy la API corrió en 5080, no en el 5000 que asume el README).
- [ ] Login real desde la UI (`LoginPage.tsx`) contra la API y confirmar que el
      `AuthContext` guarda el access token y la cookie de refresh sobrevive.
- [ ] Dashboard: que el `SubtotalCard` pegue a `/api/income/subtotal` con datos
      reales (aunque sea con la tabla `transacciones` vacía, para validar el
      contrato).

## 3. Cargar la primera CuentaMercadoPago de prueba
- [ ] No hay endpoint para esto todavía. Camino más rápido: script SQL/psql que
      inserte una fila en `cuentas_mercado_pago` con un `AccessTokenProtegido`
      generado llamando a `ITokenProtector.Protect(...)` (se puede armar un
      pequeño endpoint temporal o un test de integración que lo haga una vez).
- [ ] Usar credenciales de **sandbox/test** de Mercado Pago para esto, no
      producción.

## 4. Probar el flujo de Webhook end-to-end
- [ ] Levantar un túnel HTTPS público (ngrok u otro) hacia `localhost:5080`,
      porque Mercado Pago no puede pegarle a `localhost`.
- [ ] Configurar esa URL como webhook en el panel de la cuenta de prueba de MP.
- [ ] Disparar un pago de test desde MP y verificar:
  - Que `POST /webhooks/mercadopago` valida la firma y escribe en `outbox_events`.
  - Que `OutboxProcessorService` lo levanta dentro de los 5s, llama a
    `MercadoPagoClient`, y crea la `Transaccion` correspondiente.
  - Que el subtotal en `/api/income/subtotal` refleja el nuevo monto.

## 5. Probar SignalR en tiempo real
- [ ] Conectar el frontend (`signalrConnection.ts` / `useIncomeRealtime.ts`) al
      hub `/hubs/income` y confirmar que al procesarse un webhook llega la
      notificación en vivo al Dashboard sin recargar.

## 6. Limpieza / hardening antes de un deploy real
- [ ] Reemplazar el `Jwt:SigningKey` placeholder de
      `appsettings.Development.json` por uno generado (`openssl rand -base64 48`)
      y mover a secrets/variables de entorno reales para producción.
- [ ] Decidir Docker vs Postgres nativo de forma definitiva. Si se quiere volver
      a Docker más adelante, hay que resolver el choque de puerto 5432 con el
      servicio nativo de Windows (pararlo o remapear puerto en
      `docker-compose.yml`).
- [ ] Documentar en el README real (no solo en este roadmap) cómo levantar todo
      desde cero en una máquina nueva, una vez que los puntos anteriores estén
      resueltos — el README actual todavía dice "esto no fue compilado ni
      ejecutado", lo cual ya no es cierto.
- [ ] Revisar si conviene mover la creación de rol/DB de Postgres (`mp_user`,
      `mp_tracker`) a un script versionado en `scripts/` en vez de quedar como
      pasos manuales hechos hoy a mano.

## Notas rápidas para arrancar mañana
- Postgres nativo de Windows ya tiene todo creado — no hace falta repetir nada
  de migraciones, solo arrancar la API.
- Para levantar la API: `$env:ASPNETCORE_ENVIRONMENT="Development"; dotnet run --project src/MercadoPagoTracker.Api --urls "http://localhost:5080"`.
- El proceso de la API se paró al cerrar la sesión de hoy — no quedó nada corriendo.
