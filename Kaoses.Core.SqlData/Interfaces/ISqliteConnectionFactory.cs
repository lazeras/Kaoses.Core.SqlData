using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace Kaoses.Core.SqlData.Interfaces
{
    /// <summary>
    /// Factory for creating SQLite connections without exposing provider types to callers.
    /// </summary>
    public interface ISqliteConnectionFactory
    {
        /// <summary>
        /// The configured connection string.
        /// </summary>
        string ConnectionString { get; }

        /// <summary>
        /// Creates a new (closed) <see cref="DbConnection"/> instance.
        /// Caller is responsible for opening/disposing.
        /// </summary>
        DbConnection CreateConnection();

        /// <summary>
        /// Creates and opens a <see cref="DbConnection"/> asynchronously.
        /// </summary>
        Task<DbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default);
    }
}
