using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;

using log4net;

using Npgsql;

namespace PCAxis.Sql
{
    /// <summary>
    /// Finds a data table's columns in PostgreSQL however they were created.
    /// <para>
    /// The SQL names a data table and its columns without quotes, as the metadata spells them. PostgreSQL makes an
    /// unquoted name lower case, but only A-Z: OMRÅDE is looked up as omrÅde. A column created without quotes as
    /// OMRÅDE is stored as omrÅde too, so it is found. One created with quotes under another spelling, such as
    /// "område" or "OMRÅDE", is not, and the table's data fails with 42703.
    /// </para>
    /// <para>
    /// So the data table's real column names are looked up, matched to the metadata's names regardless of case,
    /// and the table is read through a select that gives them the names the rest of the SQL uses. Nothing changes
    /// when every name is already found.
    /// </para>
    /// </summary>
    internal static class PostgresDataTableSource
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(PostgresDataTableSource));

        /// <summary>
        /// What to read the data table from in a FROM clause: the table name as it is, its quoted real name, or a
        /// select that renames its columns.
        /// </summary>
        /// <param name="connection">An open or closed connection to the database. Left as it was found.</param>
        /// <param name="tableName">The data table as the SQL names it: schema.table, or table.</param>
        /// <param name="metadataNames">The column names the SQL uses: variables, contents and attributes.</param>
        internal static string Get(DbConnection connection, string tableName, ICollection<string> metadataNames)
        {
            SplitName(tableName, out string schema, out string table);
            bool opened = false;
            try
            {
                if (connection.State != ConnectionState.Open)
                {
                    connection.Open();
                    opened = true;
                }
                using (var command = (NpgsqlCommand)connection.CreateCommand())
                {
                    command.CommandText =
                        "SELECT table_schema, table_name, column_name FROM information_schema.columns" +
                        " WHERE lower(table_name) = lower(@table) AND " +
                        (schema == null ? "table_schema = ANY (current_schemas(false))" : "lower(table_schema) = lower(@schema)") +
                        " ORDER BY table_schema, table_name, ordinal_position";
                    command.Parameters.AddWithValue("table", table);
                    if (schema != null)
                    {
                        command.Parameters.AddWithValue("schema", schema);
                    }

                    var found = new List<Tuple<string, string, string>>();
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            found.Add(Tuple.Create(reader.GetString(0), reader.GetString(1), reader.GetString(2)));
                        }
                    }
                    if (found.Count == 0)
                    {
                        return tableName;
                    }

                    // The table an unquoted name finds, if there is one; otherwise the first that matches.
                    var tables = found.GroupBy(f => Tuple.Create(f.Item1, f.Item2)).ToList();
                    var chosen = tables.FirstOrDefault(g => g.Key.Item2 == Fold(table) && (schema == null || g.Key.Item1 == Fold(schema)))
                        ?? tables[0];
                    return Build(tableName, schema == null ? null : chosen.Key.Item1, chosen.Key.Item2,
                        chosen.Select(f => f.Item3).ToList(), metadataNames);
                }
            }
            catch (DbException e)
            {
                // The data query then runs as it always did.
                log.Warn("Could not look up the columns of " + tableName + ": " + e.Message);
                return tableName;
            }
            finally
            {
                if (opened)
                {
                    connection.Close();
                }
            }
        }

        /// <summary>
        /// The FROM source for a data table whose real schema, table and column names are known. Returns
        /// <paramref name="tableName"/> unchanged when every name is found without quotes.
        /// </summary>
        /// <param name="tableName">The data table as the SQL names it: schema.table, or table.</param>
        /// <param name="realSchema">Its real schema name, or null when the SQL gives none.</param>
        /// <param name="realTable">Its real table name.</param>
        /// <param name="realColumns">Its real column names, in their order.</param>
        /// <param name="metadataNames">The column names the SQL uses.</param>
        internal static string Build(string tableName, string realSchema, string realTable, IList<string> realColumns, ICollection<string> metadataNames)
        {
            SplitName(tableName, out string schema, out string table);
            var byLowerCase = new Dictionary<string, string>();
            foreach (string name in metadataNames)
            {
                string key = name.ToLowerInvariant();
                if (!byLowerCase.ContainsKey(key))
                {
                    byLowerCase.Add(key, name);
                }
            }

            bool renamed = false;
            var columns = new List<string>(realColumns.Count);
            foreach (string column in realColumns)
            {
                // Without quotes, so that the name folds as it does where the SQL uses it.
                if (byLowerCase.TryGetValue(column.ToLowerInvariant(), out string name) && column != Fold(name))
                {
                    columns.Add(Quote(column) + " AS " + name);
                    renamed = true;
                }
                else
                {
                    columns.Add(Quote(column));
                }
            }

            bool quoteTable = realTable != Fold(table) || (schema != null && realSchema != Fold(schema));
            string realName = (realSchema == null ? "" : Quote(realSchema) + ".") + Quote(realTable);
            if (renamed)
            {
                return "(SELECT " + string.Join(", ", columns) + " FROM " + realName + ")";
            }
            return quoteTable ? realName : tableName;
        }

        /// <summary>A name as PostgreSQL makes it when it is not quoted: A-Z become a-z, and nothing else changes.</summary>
        internal static string Fold(string name)
        {
            var chars = name.ToCharArray();
            for (int i = 0; i < chars.Length; i++)
            {
                if (chars[i] >= 'A' && chars[i] <= 'Z')
                {
                    chars[i] = (char)(chars[i] + ('a' - 'A'));
                }
            }
            return new string(chars);
        }

        internal static string Quote(string name)
        {
            return "\"" + name.Replace("\"", "\"\"") + "\"";
        }

        private static void SplitName(string tableName, out string schema, out string table)
        {
            int dot = tableName.LastIndexOf('.');
            schema = dot > 0 ? tableName.Substring(0, dot) : null;
            table = dot > 0 ? tableName.Substring(dot + 1) : tableName;
        }
    }
}
