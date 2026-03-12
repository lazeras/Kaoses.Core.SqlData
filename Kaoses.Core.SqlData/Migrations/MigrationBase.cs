using Kaoses.Core.SqlData.Interfaces;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;

namespace Kaoses.Core.SqlData.Migrations
{
    /// <summary>
    /// Base class to simplify writing migrations.
    /// </summary>
    public abstract class MigrationBase : IMigration
    {
        public int Version { get; }
        public string? Name { get; }

        protected MigrationBase(int version, string? name = null)
        {
            Version = version;
            Name = name;
        }

        public abstract Task UpAsync(DbConnection connection, CancellationToken cancellationToken = default);

        /// <summary>
        /// Helper to execute a non-query SQL statement on the provided open connection.
        /// Supports optional named parameters.
        /// </summary>
        protected static async Task ExecuteNonQueryAsync(DbConnection connection, string sql, IDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default)
        {
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            AddParameters(cmd, parameters);
            await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
        }

        /// <summary>
        /// Helper to execute a scalar SQL statement and return the result.
        /// </summary>
        protected static async Task<object?> ExecuteScalarAsync(DbConnection connection, string sql, IDictionary<string, object?>? parameters = null, CancellationToken cancellationToken = default)
        {
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = sql;
            AddParameters(cmd, parameters);
            return await cmd.ExecuteScalarAsync(cancellationToken).ConfigureAwait(false);
        }

        private static void AddParameters(DbCommand cmd, IDictionary<string, object?>? parameters)
        {
            if (parameters == null) return;

            foreach (var kv in parameters)
            {
                var name = kv.Key ?? string.Empty;
                if (!name.StartsWith("$") && !name.StartsWith("@"))
                {
                    // default to $ prefix used elsewhere in the library
                    name = "$" + name;
                }

                var p = cmd.CreateParameter();
                p.ParameterName = name;
                p.Value = kv.Value ?? System.DBNull.Value;
                cmd.Parameters.Add(p);
            }
        }
    }
}
