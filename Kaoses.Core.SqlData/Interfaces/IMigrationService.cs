using System.Threading;
using System.Threading.Tasks;

namespace Kaoses.Core.SqlData.Interfaces
{
    /// <summary>
    /// Service responsible for applying registered migrations.
    /// </summary>
    public interface IMigrationService
    {
        /// <summary>
        /// Apply any pending migrations in order.
        /// </summary>
        Task MigrateAsync(CancellationToken cancellationToken = default);
    }
}
