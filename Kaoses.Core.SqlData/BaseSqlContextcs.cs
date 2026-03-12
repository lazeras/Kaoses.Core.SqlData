using Microsoft.Data.Sqlite;
using System;
using System.Data.Common;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Kaoses.Core.SqlData
{
    /// <summary>
    /// Lightweight base helper for components that need to create SQLite connections.
    /// </summary>
    internal class BaseSqlContextcs
    {
        private readonly string _connectionString;

        public BaseSqlContextcs(string connectionString = "Data Source=app.db")
        {
            _connectionString = connectionString;
        }

        protected DbConnection CreateConnection()
        {
            return new SqliteConnection(_connectionString);
        }
    }
}
