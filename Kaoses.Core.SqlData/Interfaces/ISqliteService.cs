using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Kaoses.Core.SqlData.Interfaces
{
    /// <summary>
    /// Defines the contract for SQLite service operations.
    /// </summary>
    public interface ISqliteService
    {
        /// <summary>
        /// Initializes the SQLite service, preparing the database for use.
        /// </summary>
        void Init();

        /// <summary>
        /// Asynchronously initializes the SQLite service, preparing the database for use.
        /// </summary>
        Task InitAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Creates a new (closed) <see cref="DbConnection"/> for the configured SQLite database.
        /// Caller is responsible for opening/disposing.
        /// </summary>
        DbConnection CreateConnection();

        /// <summary>
        /// Creates and opens a <see cref="DbConnection"/> asynchronously.
        /// </summary>
        Task<DbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken = default);
    }
}
