using Kaoses.Core.SqlData.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Kaoses.Core.SqlData.Migrations
{
    /// <summary>
    /// Simple migration runner that applies registered <see cref="IMigration"/> instances in order.
    /// </summary>
    public class MigrationService : IMigrationService
    {
        private readonly Interfaces.ISqliteConnectionFactory _factory;
        private readonly IEnumerable<IMigration> _migrations;
        private readonly ILogger<MigrationService>? _logger;
        private readonly Interfaces.IMigrationLocker? _locker;
        private readonly TimeSpan _lockTimeout;

        public MigrationService(Interfaces.ISqliteConnectionFactory factory, IEnumerable<IMigration> migrations, ILogger<MigrationService>? logger = null, Interfaces.IMigrationLocker? locker = null, TimeSpan? lockTimeout = null)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
            _migrations = migrations ?? Enumerable.Empty<IMigration>();
            _logger = logger;
            _locker = locker;
            _lockTimeout = lockTimeout ?? TimeSpan.FromSeconds(30);
        }

        public async Task MigrateAsync(CancellationToken cancellationToken = default)
        {
            await using var conn = await _factory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);

            string? token = null;
            try
            {
                if (_locker != null)
                {
                    _logger?.LogInformation("Acquiring migration lock...");
                    token = await _locker.AcquireAsync(conn, _lockTimeout, cancellationToken).ConfigureAwait(false);
                    if (token == null)
                    {
                        throw new TimeoutException($"Could not acquire migration lock within {_lockTimeout}.");
                    }
                    _logger?.LogInformation("Migration lock acquired.");
                }

                await EnsureMigrationsTableAsync(conn, cancellationToken).ConfigureAwait(false);

                var applied = await GetAppliedVersionsAsync(conn, cancellationToken).ConfigureAwait(false);
                var toApply = _migrations.OrderBy(m => m.Version).Where(m => !applied.Contains(m.Version)).ToList();

                foreach (var migration in toApply)
                {
                    _logger?.LogInformation("Applying migration {Version} - {Name}", migration.Version, migration.Name);

                    await using var tx = conn.BeginTransaction();
                    try
                    {
                        await migration.UpAsync(conn, cancellationToken).ConfigureAwait(false);

                        await using (var cmd = conn.CreateCommand())
                        {
                            cmd.Transaction = tx;
                            cmd.CommandText = "INSERT INTO __Migrations (Version, Name, AppliedUtc) VALUES ($version, $name, $applied);";
                            var p1 = cmd.CreateParameter(); p1.ParameterName = "$version"; p1.Value = migration.Version; cmd.Parameters.Add(p1);
                            var p2 = cmd.CreateParameter(); p2.ParameterName = "$name"; p2.Value = migration.Name ?? string.Empty; cmd.Parameters.Add(p2);
                            var p3 = cmd.CreateParameter(); p3.ParameterName = "$applied"; p3.Value = DateTime.UtcNow.ToString("o"); cmd.Parameters.Add(p3);
                            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                        }

                        tx.Commit();
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogError(ex, "Migration {Version} failed", migration.Version);
                        try { tx.Rollback(); } catch { }
                        throw;
                    }
                }
            }
            finally
            {
                if (_locker != null && token != null)
                {
                    try
                    {
                        await _locker.ReleaseAsync(conn, token, cancellationToken).ConfigureAwait(false);
                        _logger?.LogInformation("Migration lock released.");
                    }
                    catch (Exception ex)
                    {
                        _logger?.LogWarning(ex, "Failed to release migration lock.");
                    }
                }
            }
        }

        private static async Task EnsureMigrationsTableAsync(DbConnection conn, CancellationToken cancellationToken)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "CREATE TABLE IF NOT EXISTS __Migrations (Version INTEGER PRIMARY KEY, Name TEXT, AppliedUtc TEXT);";
            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        private static async Task<HashSet<int>> GetAppliedVersionsAsync(DbConnection conn, CancellationToken cancellationToken)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT Version FROM __Migrations;";
            var set = new HashSet<int>();
            await using var reader = await cmd.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                if (!reader.IsDBNull(0))
                {
                    set.Add(reader.GetInt32(0));
                }
            }

            return set;
        }
    }
}
