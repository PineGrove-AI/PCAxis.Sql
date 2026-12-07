using System;
using System.Data;
using System.IO;
using System.Xml.Serialization;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using PCAxis.Sql.DbClient;
using PCAxis.Sql.DbConfig;

namespace PCAxis.Sql.UnitTest
{
    // None of these tests open a connection.
    [TestClass]
    public class PostgresTests
    {
        private const string ConnectionString = "Host=localhost;Database=cnmm";

        [TestMethod]
        [TestCategory("Unit")]
        public void ConnectionType_WithPostgres_CanBeReadFromConfig()
        {
            var xml = "<ConnectionType databaseType=\"POSTGRESQL\" dataProvider=\"Postgres\" />";

            var connection = (ConnectionType)new XmlSerializer(typeof(ConnectionType)).Deserialize(new StringReader(xml));

            Assert.AreEqual(ConnectionTypeDataProvider.Postgres, connection.dataProvider);
            Assert.AreEqual(ConnectionTypeDatabaseType.POSTGRESQL, connection.databaseType);
        }

        [TestMethod]
        [TestCategory("Unit")]
        [DataRow("Postgres")]
        [DataRow("POSTGRES")]
        public void Is_WithPostgres_ReturnsParameterReference(string dataProvider)
        {
            var column = new Column4Parameterized("ColName", "TableAlias", "ModelName", dataProvider);

            Assert.AreEqual("TableAlias.ColName = @aModelName", column.Is());
        }

        [TestMethod]
        [TestCategory("Unit")]
        public void TemporaryTables_WithPostgres_UsePostgresSyntax()
        {
            using var command = new PxSqlCommandForTempTables("POSTGRESQL", "Postgres", ConnectionString);

            Assert.AreEqual("TEMPORARY", command.getKeywordAfterCreateIndicatingTempTable().Trim());
            Assert.AreEqual("ON COMMIT PRESERVE ROWS", command.getTempTableCreateCommandEndClause().Trim());
            Assert.AreEqual("", command.getPrefixIndicatingTempTable());
            Assert.IsTrue(command.getProgramMustTruncAndDropTempTable());
            Assert.AreEqual("@name", command.GetParameterRef("name"));
        }

        [TestMethod]
        [TestCategory("Unit")]
        [DataRow(DateTimeKind.Local)]
        [DataRow(DateTimeKind.Utc)]
        [DataRow(DateTimeKind.Unspecified)]
        public void GetDateParameter_WithPostgres_IsWithoutTimeZone(DateTimeKind kind)
        {
            using var command = new PxSqlCommandForTempTables("POSTGRESQL", "Postgres", ConnectionString);

            var parameter = command.GetDateParameter("aFrom", new DateTime(2026, 1, 2, 3, 4, 5, kind));

            Assert.AreEqual(DbType.DateTime2, parameter.DbType);
            Assert.AreEqual(new DateTime(2026, 1, 2, 3, 4, 5), parameter.Value);
            Assert.AreEqual(DateTimeKind.Unspecified, ((DateTime)parameter.Value).Kind);
        }

        [TestMethod]
        [TestCategory("Unit")]
        [DataRow("MSSQLSERVER", "Sql")]
        [DataRow("ORACLE", "Oracle")]
        public void GetDateParameter_WithOtherProviders_IsUnchanged(string databaseType, string dataProvider)
        {
            var date = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Local);
            using var command = new PxSqlCommandForTempTables(databaseType, dataProvider, "Data Source=localhost");

            var parameter = command.GetDateParameter("aFrom", date);

            Assert.AreEqual(DbType.DateTime, parameter.DbType);
            Assert.AreEqual(date, parameter.Value);
        }
    }
}
