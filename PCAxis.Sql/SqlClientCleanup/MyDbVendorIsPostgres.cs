using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;

using Npgsql;

namespace PCAxis.Sql.SqlClientCleanup
{
    /// <summary>
    /// The PostgreSQL version of MyDbVendor.
    /// </summary>
    internal class MyDbVendorIsPostgres : MyDbVendor
    {
        internal MyDbVendorIsPostgres(string connectionString)
            : base(new NpgsqlConnection(connectionString), connectionString)
        {
            KeywordAfterCreateIndicatingTempTable = "TEMPORARY";
            TempTableCreateCommandEndClause = "ON COMMIT PRESERVE ROWS";

            // Temporary tables live as long as the session, and pooled sessions outlive a request.
            ProgramMustTrunCAndDropTempTable = true;
        }

        internal override DataSet GetDataSet()
        {
            // See PCAxis.Sql.DbClient.MyDbVendorIsPostgres.
            return new DataSet { Locale = CultureInfo.InvariantCulture };
        }

        internal override DbConnection CreateDbConnection()
        {
            return new NpgsqlConnection(ConnectionString);
        }

        internal override string GetDataTableSource(string tableName, ICollection<string> metadataNames)
        {
            return PostgresDataTableSource.Get(this.dbconn, tableName, metadataNames);
        }

        internal override DbConnectionStringBuilder GetDbConnectionStringBuilder(string connectionString)
        {
            return new NpgsqlConnectionStringBuilder(connectionString);
        }

        internal override DbCommand GetDbCommand(string commandString)
        {
            return new NpgsqlCommand(commandString, (NpgsqlConnection)this.dbconn);
        }

        internal override DbDataAdapter GetDbDataAdapter(string selectString)
        {
            return new NpgsqlDataAdapter(selectString, ConnectionString);
        }

        internal override DbParameter GetEmptyDbParameter()
        {
            return new NpgsqlParameter();
        }

        internal override string GetParameterRef(string propertyName)
        {
            return "@" + propertyName;
        }
    }
}
