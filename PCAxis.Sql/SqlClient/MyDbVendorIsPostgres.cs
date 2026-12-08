using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;

using Npgsql;

namespace PCAxis.Sql.DbClient
{
    /// <summary>
    /// The PostgreSQL version of MyDbVendor.
    /// </summary>
    internal class MyDbVendorIsPostgres : MyDbVendor
    {
        internal MyDbVendorIsPostgres(string connectionString)
            : base(new NpgsqlConnection(connectionString))
        {
            KeywordAfterCreateIndicatingTempTable = "TEMPORARY";
            TempTableCreateCommandEndClause = "ON COMMIT PRESERVE ROWS";

            // Temporary tables live as long as the session, and pooled sessions outlive a request.
            ProgramMustTrunCAndDropTempTable = true;
        }

        internal override DataSet GetDataSet()
        {
            // PostgreSQL folds unquoted column names to lower case, so they are looked up case-insensitively.
            // See ManualTests.OracleCultureBugTest for what goes wrong in some cultures.
            return new DataSet { Locale = CultureInfo.InvariantCulture };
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
            return new NpgsqlDataAdapter(selectString, (NpgsqlConnection)this.dbconn);
        }

        internal override DbParameter GetEmptyDbParameter()
        {
            return new NpgsqlParameter();
        }

        internal override void SetDateValue(DbParameter parameter, DateTime value)
        {
            // Npgsql sends DbType.DateTime as "timestamp with time zone" and only accepts UTC values for it.
            // The dates in the CNMM are without time zone, which is DbType.DateTime2.
            parameter.DbType = DbType.DateTime2;
            parameter.Value = DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
        }

        internal override string GetParameterRef(string propertyName)
        {
            return "@" + propertyName;
        }
    }
}
