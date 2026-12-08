using System.Collections.Generic;
using System.Collections.Specialized;
using System.Data;
using System.Data.Common;

namespace PCAxis.Sql
{
    public interface PxSqlCommand : System.IDisposable
    {
        DbConnectionStringBuilder connectionStringBuilder();
        int ExecuteNonQuery(string commandString);
        DataSet ExecuteSelect(string selectString);
        DataSet ExecuteSelect(string selectString, DbParameter[] parameters);
        string getConcatString(params string[] myStrings);

        /// <summary>
        /// What to read a data table from in a FROM clause: the table itself, or, where the database may store its
        /// columns under another spelling than the metadata's (PostgreSQL), a select that gives them the names the
        /// SQL uses.
        /// </summary>
        /// <param name="tableName">The data table as the SQL names it: schema.table, or table.</param>
        /// <param name="metadataNames">The column names the SQL uses: variables, contents and attributes.</param>
        string GetDataTableSource(string tableName, ICollection<string> metadataNames);
        string getExtraDotForDatatables();
        string getKeywordAfterCreateIndicatingTempTable();
        string getOracleNinja1();
        string getOracleNinja2();
        string GetParameterRef(string propertyName);
        string getPrefixIndicatingTempTable();
        bool getProgramMustTruncAndDropTempTable();
        DbParameter GetStringParameter(string parameterName, string parameterValue);
        string getTempTableCreateCommandEndClause();
        string getUniqueNumber(int lengthOfOtherChars);
        int InsertBulk(StringCollection commandStrings, int numberInBulk);
        string MakeTempTable(string VariableName, string VariableNumber, bool makeGroupFactorCol, bool UseTemporaryTables, StringCollection childCodes, StringCollection parentCodes, List<int> parentCodeCounterList);
        string MakeTempTableJustValues(string VariableName, string VariableNumber, bool UseTemporaryTables, StringCollection valueCodes);
    }
}