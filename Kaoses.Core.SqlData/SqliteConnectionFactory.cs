using Kaoses.Core.SqlData.Interfaces;
using Microsoft.Data.Sqlite;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace Kaoses.Core.SqlData
{
    /// <summary>
    /// Simple implementation of <see cref="ISqliteConnectionFactory"/> using Microsoft.Data.Sqlite.
    /// </summary>
    public class SqliteConnectionFactory : ISqliteConnectionFactory
    {
        public string ConnectionString { get; }

        public SqliteConnectionFactory(string connectionString)
        {
            ConnectionString = connectionString;
        }

        public DbConnection CreateConnection()
        {
            return new SqliteConnection(ConnectionString);
        }

        public async Task<DbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default)
        {
            var conn = new SqliteConnection(ConnectionString);
            await conn.OpenAsync(cancellationToken).ConfigureAwait(false);
            return conn;
        }
    }
}
