using Kaoses.Core.SqlData.Interfaces;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;

namespace Kaoses.Core.SqlData.Migrations
{
    /// <summary>
    /// Example migration that creates the People table.
    /// </summary>
    public class InitialCreateMigration : MigrationBase, IMigration
    {
        public InitialCreateMigration() : base(1, "InitialCreate") { }

        public override async Task UpAsync(DbConnection connection, CancellationToken cancellationToken = default)
        {
            await ExecuteNonQueryAsync(connection, "CREATE TABLE IF NOT EXISTS People (Id INTEGER PRIMARY KEY, Name TEXT);", null, cancellationToken).ConfigureAwait(false);
        }
    }
}
