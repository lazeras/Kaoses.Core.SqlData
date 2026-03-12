using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace Kaoses.Core.SqlData.Interfaces
{
    /// <summary>
    /// Provides a cross-process lock for running migrations.
    /// </summary>
    public interface IMigrationLocker
    {
        /// <summary>
        /// Attempts to acquire the migration lock using the provided open connection.
        /// Returns a token (opaque string) that must be passed to <see cref="ReleaseAsync"/> to release the lock.
        /// Returns null if the lock could not be acquired within the specified timeout.
        /// </summary>
        Task<string?> AcquireAsync(DbConnection connection, System.TimeSpan timeout, CancellationToken cancellationToken = default);

        /// <summary>
        /// Releases the migration lock previously acquired with the returned token.
        /// </summary>
        Task ReleaseAsync(DbConnection connection, string token, CancellationToken cancellationToken = default);
    }
}
