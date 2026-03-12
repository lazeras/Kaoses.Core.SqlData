using Kaoses.Core.SqlData.Interfaces;
using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace Kaoses.Core.SqlData.Migrations
{
    /// <summary>
    /// SQLite implementation of IMigrationLocker using a lock table and retry semantics.
    /// </summary>
    public class SqliteMigrationLocker : IMigrationLocker
    {
        private const string LockName = "__migration_lock";
        private readonly TimeSpan _retryDelay = TimeSpan.FromMilliseconds(250);

        public SqliteMigrationLocker()
        {
        }

        public async Task<string?> AcquireAsync(DbConnection connection, TimeSpan timeout, CancellationToken cancellationToken = default)
        {
            if (connection is null) throw new ArgumentNullException(nameof(connection));
            var start = DateTime.UtcNow;
            var token = Guid.NewGuid().ToString("D");

            // Ensure lock table exists
            await using (var cmd = connection.CreateCommand())
            {
                cmd.CommandText = "CREATE TABLE IF NOT EXISTS __MigrationLock (Name TEXT PRIMARY KEY, AcquiredUtc TEXT, InstanceId TEXT);";
                await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            while (DateTime.UtcNow - start < timeout)
            {
                try
                {
                    await using var tx = connection.BeginTransaction();
                    await using (var cmd = connection.CreateCommand())
                    {
                        cmd.Transaction = tx;
                        cmd.CommandText = "INSERT INTO __MigrationLock (Name, AcquiredUtc, InstanceId) VALUES ($name, $utc, $id);";
                        var p1 = cmd.CreateParameter(); p1.ParameterName = "$name"; p1.Value = LockName; cmd.Parameters.Add(p1);
                        var p2 = cmd.CreateParameter(); p2.ParameterName = "$utc"; p2.Value = DateTime.UtcNow.ToString("o"); cmd.Parameters.Add(p2);
                        var p3 = cmd.CreateParameter(); p3.ParameterName = "$id"; p3.Value = token; cmd.Parameters.Add(p3);

                        await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                    }

                    tx.Commit();

                    // Acquired
                    return token;
                }
                catch (DbException)
                {
                    // Likely already held by another process. Wait and retry.
                    try { await Task.Delay(_retryDelay, cancellationToken).ConfigureAwait(false); } catch (OperationCanceledException) { break; }
                    continue;
                }
            }

            return null;
        }

        public async Task ReleaseAsync(DbConnection connection, string token, CancellationToken cancellationToken = default)
        {
            if (connection is null) throw new ArgumentNullException(nameof(connection));
            if (string.IsNullOrEmpty(token)) return;

            await using var tx = connection.BeginTransaction();
            try
            {
                await using var cmd = connection.CreateCommand();
                cmd.Transaction = tx;
                cmd.CommandText = "DELETE FROM __MigrationLock WHERE InstanceId = $id;";
                var p = cmd.CreateParameter(); p.ParameterName = "$id"; p.Value = token; cmd.Parameters.Add(p);
                await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
                tx.Commit();
            }
            catch
            {
                try { tx.Rollback(); } catch { }
                throw;
            }
        }
    }
}
