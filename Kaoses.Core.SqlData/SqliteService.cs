using Kaoses.Core.SqlData.Interfaces;
using Microsoft.Data.Sqlite;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Kaoses.Core.SqlData
{
    /// <summary>
    /// Provides SQLite database operations and initialization logic.
    /// Implements <see cref="ISqliteService"/> for dependency injection.
    /// </summary>
    public class SqliteService : ISqliteService
    {
        private readonly Interfaces.ISqliteConnectionFactory _factory;

        /// <summary>
        /// Initializes a new instance of the <see cref="SqliteService"/> class with the specified connection string.
        /// </summary>
        /// <param name="connectionString">The SQLite database connection string. Defaults to "Data Source=app.db".</param>
        public SqliteService(string connectionString = "Data Source=app.db")
        {
            _factory = new SqliteConnectionFactory(connectionString);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="SqliteService"/> class with a connection factory.
        /// </summary>
        /// <param name="factory">The connection factory to use.</param>
        public SqliteService(Interfaces.ISqliteConnectionFactory factory)
        {
            _factory = factory ?? throw new ArgumentNullException(nameof(factory));
        }

        /// <summary>
        /// Initializes the SQLite database and ensures the People table exists.
        /// </summary>
        public void Init()
        {
            // Keep synchronous compatibility by calling the async implementation.
            InitAsync().GetAwaiter().GetResult();
        }

        public async Task InitAsync(CancellationToken cancellationToken = default)
        {
            await using var conn = await _factory.CreateOpenConnectionAsync(cancellationToken).ConfigureAwait(false);

            // Enable foreign keys and WAL for better concurrency by default
            await using (var pragma = conn.CreateCommand())
            {
                pragma.CommandText = "PRAGMA foreign_keys = ON; PRAGMA journal_mode = WAL;";
                await pragma.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }

            // Ensure a simple example table exists. Consumers can run migrations themselves.
            await using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "CREATE TABLE IF NOT EXISTS People (Id INTEGER PRIMARY KEY, Name TEXT);";
                await cmd.ExecuteNonQueryAsync(cancellationToken).ConfigureAwait(false);
            }
        }

        public DbConnection CreateConnection()
        {
            return _factory.CreateConnection();
        }

        public Task<DbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default)
        {
            return _factory.CreateOpenConnectionAsync(cancellationToken);
        }
    }
}
