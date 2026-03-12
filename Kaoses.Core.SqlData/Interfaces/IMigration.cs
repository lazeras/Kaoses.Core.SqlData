using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace Kaoses.Core.SqlData.Interfaces
{
    /// <summary>
    /// Represents a single database migration.
    /// </summary>
    public interface IMigration
    {
        /// <summary>
        /// Monotonic migration version. Higher numbers run after lower numbers.
        /// </summary>
        int Version { get; }

        /// <summary>
        /// Optional human friendly name for the migration.
        /// </summary>
        string? Name { get; }

        /// <summary>
        /// Applies the migration to the provided open connection. Implementations should be idempotent when possible.
        /// </summary>
        Task UpAsync(DbConnection connection, CancellationToken cancellationToken = default);
    }
}