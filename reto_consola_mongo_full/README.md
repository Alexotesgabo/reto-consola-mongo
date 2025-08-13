# Reto Avanzado: Consola + API con MongoDB

## Cómo correr rápido (dev)
1. Levanta Mongo en Docker:
   ```bash
   docker compose -f ./scripts/docker-compose.yml up -d
   ```
2. Variables de entorno para la API (PowerShell):
   ```powershell
   $env:MONGO_CONNECTION="mongodb://localhost:27017"
   $env:JWT_KEY="cambia-esta-clave-super-segura-32b"
   $env:JWT_ISSUER="retolab"
   $env:JWT_AUDIENCE="retoclients"
   ```
3. API (puerto 5000 por defecto de Kestrel en dev):
   ```bash
   dotnet run --project ./Reto.Api
   ```
4. App de consola (cliente):
   ```bash
   dotnet run --project ./Reto.ConsoleApp
   # Cuando pida Base URL, escribe http://localhost:5000
   ```

## Qué se corrigió (mapa con el enunciado)
- Secretos hardcodeados → **Variables de entorno** (`MONGO_CONNECTION`, `JWT_*`). Program.cs los lee.
- Contraseñas en texto plano → **BCrypt** con salt por usuario (`AuthService`).
- Login con token estático → **`TokenService`** genera JWT con claims y expiración.
- Exposición de `Password` → **DTOs de salida** (`UserResponse`, `ProductDto`), nunca devolvemos `PasswordHash`.
- Uso bloqueante en Mongo → **Métodos async** (`InsertOneAsync`, `Find`, `UpdateOneAsync` con `await`).
- Creación repetida de `MongoClient` → **Singleton** y `IMongoDatabase` inyectado.
- Bug en `UpdatePassword` → Validamos password actual, re-hasheamos y actualizamos con filtro por `Id`.
- CORS y HTTPS → **CORS restringido** y `UseHttpsRedirection`.
- Falta de validación → **FluentValidation** en todas las entradas.
- Sin rate-limiting → **RateLimiter** básico en `/auth/*`.

## Tests
- `Reto.Tests/ValidationTests.cs` incluye ejemplos de pruebas sobre validadores.

## Semillas
- `scripts/seed.js` con datos de ejemplo.
