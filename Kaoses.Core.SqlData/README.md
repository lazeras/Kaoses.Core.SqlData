# Kaoses.Core.SqlData

Lightweight helpers for working with SQLite without leaking provider types into consumers. Designed for small apps and libraries that want:

- A connection factory abstraction (`ISqliteConnectionFactory`) that returns `DbConnection`.
- A small `ISqliteService` for initialization and connection helpers.
- Migration support with a simple `IMigration`/`IMigrationService` runner.
- Automatic migration execution at startup via a hosted service (optional).

## Features

- `ISqliteConnectionFactory` / `SqliteConnectionFactory` — create `DbConnection` instances.
- `ISqliteService` / `SqliteService` — initialize DB, create/open connections, async APIs.
- `IMigration` / `MigrationBase` — simple base class and interface for migrations.
- `IMigrationService` / `MigrationService` — applies migrations in order and records applied versions in `__Migrations` table.
- `MigrationHostedService` — optional hosted service that runs migrations automatically during app startup.
- `ServiceCollectionExtensions.AddSqliteCore(...)` — DI registration helpers.

## Installation

This project is intended to be referenced directly or packaged as a NuGet package. The project depends on `Microsoft.Data.Sqlite` and `Microsoft.Extensions.Hosting` (for the hosted service).

If using configuration, add a connection string to `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=app.db"
  }
}
```

## Registering services

In a `WebApplication` or generic host, register the library and your migrations:

```csharp
using Kaoses.Core.SqlData;
using Kaoses.Core.SqlData.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Option A: read from configuration (looks up ConnectionStrings:<key> or configuration[key])
builder.Services.AddSqliteCore(builder.Configuration, "DefaultConnection");

// Option B: pass the connection string directly
// builder.Services.AddSqliteCore("Data Source=app.db");

// Register your migrations (implement IMigration or inherit MigrationBase)
builder.Services.AddSingleton<IMigration, MyApp.Migrations.AddUsersMigration>();

var app = builder.Build();

// If you registered the hosted service, migrations will run automatically on startup.
await app.RunAsync();
```

To disable automatic migration execution, do not register your migrations or remove the hosted service registration.

// Assembly scanning
// The library can automatically discover and register `IMigration` implementations from assemblies.
// By default the registration scans loaded AppDomain assemblies. To limit scanning, use the overload that accepts assemblies:
// builder.Services.AddSqliteCore(builder.Configuration, "DefaultConnection", typeof(MyApp.Migrations.AddUsersMigration).Assembly);

// NOTE: scanning all loaded assemblies can register more migrations than you expect. Prefer passing the specific
// assembly(ies) that contain your migrations when possible.

## Running migrations manually

If you want to control when migrations run (for example during startup logic), call the migration service manually:

```csharp
using var scope = app.Services.CreateScope();
var migrator = scope.ServiceProvider.GetRequiredService<IMigrationService>();
await migrator.MigrateAsync();
```

## Initializing and using the SQLite service

You can use `ISqliteService` to perform initialization or to obtain connections:

```csharp
using var scope = app.Services.CreateScope();
var sqlite = scope.ServiceProvider.GetRequiredService<ISqliteService>();

// Initialize (runs PRAGMA setup and ensures the example People table exists)
await sqlite.InitAsync();

// Create and open a connection
await using var conn = await sqlite.CreateOpenConnectionAsync();
using var cmd = conn.CreateCommand();
cmd.CommandText = "SELECT COUNT(*) FROM People;";
var count = await cmd.ExecuteScalarAsync();
```

## Writing a migration (example)

Create a migration by inheriting `MigrationBase` and registering it with DI. The base class provides helpers
for executing SQL, including parameterized execution.

```csharp
using Kaoses.Core.SqlData.Migrations;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

public class AddUsersMigration : MigrationBase
{
    public AddUsersMigration() : base(2, "AddUsers") { }

    public override async Task UpAsync(DbConnection connection, CancellationToken cancellationToken = default)
    {
        // Create table
        await ExecuteNonQueryAsync(connection,
            "CREATE TABLE IF NOT EXISTS Users (Id INTEGER PRIMARY KEY, Username TEXT);",
            null,
            cancellationToken).ConfigureAwait(false);

        // Example parameterized insert
        await ExecuteNonQueryAsync(connection,
            "INSERT INTO Users (Username) VALUES ($username);",
            new Dictionary<string, object?> { ["username"] = "alice" },
            cancellationToken).ConfigureAwait(false);
    }
}
```

Register the migration (or let assembly scanning register it automatically):

```csharp
builder.Services.AddSingleton<IMigration, AddUsersMigration>();
```

Migrations are applied in ascending `Version` order and recorded in the `__Migrations` table.

## Notes and recommendations

- Public interfaces use `System.Data.Common.DbConnection` to avoid forcing consumers to reference `Microsoft.Data.Sqlite`.
- The library registers `MigrationHostedService` to run migrations automatically; if you prefer manual control, do not register the hosted service or do not register `IMigration` implementations.
- Consider additional safety/locking if running migrations in environments where multiple instances may start simultaneously.

Migration locking
-----------------

This library provides an optional migration locking abstraction to avoid concurrent migration runs across multiple processes.

- Interface: `IMigrationLocker` — acquire/release a lock using a provided open `DbConnection`.
- Default implementation: `SqliteMigrationLocker` — uses a small lock table (`__MigrationLock`) and an atomic `INSERT` to acquire the lock, with retries until a configurable timeout.

Behavior and configuration
- The `SqliteMigrationLocker` is registered by default when you call `AddSqliteCore(...)`. `MigrationService` will use any registered `IMigrationLocker` automatically.
- Default lock timeout is 30 seconds. If the lock cannot be acquired within the timeout the migration runner throws a `TimeoutException`.

How to customize
- Replace the default locker: `builder.Services.AddSingleton<IMigrationLocker, MyCustomLocker>();`
- Disable locking: if you do not want any locking, remove the `IMigrationLocker` registration before the migrations run, or register a no-op implementation:

```csharp
builder.Services.AddSingleton<IMigrationLocker>(sp => null); // not recommended; prefer an explicit no-op implementation
// or
builder.Services.AddSingleton<IMigrationLocker, NoOpMigrationLocker>();
```

Recommended usage
- For single-instance apps or CI-run migrations, you can keep the default behavior (locker registered) or skip registration.
- For multi-instance deployments that share the same SQLite file, keep the default `SqliteMigrationLocker` enabled or provide a distributed lock implementation.

Example: register and scan migrations from a specific assembly

```csharp
builder.Services.AddSqliteCore(builder.Configuration, "DefaultConnection", typeof(MyApp.Migrations.AddUsersMigration).Assembly);
```

Example: replace the default locker with a custom implementation and set a different lock timeout by registering a custom `MigrationService`:

```csharp
// register custom locker
builder.Services.AddSingleton<IMigrationLocker, MyCustomLocker>();

// register MigrationService with a custom timeout (example uses factory overload)
builder.Services.AddSingleton<IMigrationService>(sp =>
    new Kaoses.Core.SqlData.Migrations.MigrationService(
        sp.GetRequiredService<ISqliteConnectionFactory>(),
        sp.GetServices<IMigration>(),
        sp.GetRequiredService<ILogger<Kaoses.Core.SqlData.Migrations.MigrationService>>(),
        sp.GetService<IMigrationLocker>(),
        TimeSpan.FromMinutes(2)));
```
