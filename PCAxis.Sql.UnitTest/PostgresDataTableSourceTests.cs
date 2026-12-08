using System.Collections.Generic;

using Microsoft.VisualStudio.TestTools.UnitTesting;

using PCAxis.Sql.DbClient;

namespace PCAxis.Sql.UnitTest
{
    // None of these tests open a connection: Build gets the real names a lookup would find.
    [TestClass]
    public class PostgresDataTableSourceTests
    {
        private static readonly string[] Metadata = { "OMRÅDE", "TID", "FOLK", "FOLK_X" };

        [TestMethod]
        [TestCategory("Unit")]
        public void Build_WithColumnsCreatedWithoutQuotes_LeavesTheTableAsItIs()
        {
            // CREATE TABLE cnmm.FOLK1A (OMRÅDE ..., TID ..., FOLK ...) stores PostgreSQL's own spelling.
            var source = PostgresDataTableSource.Build("cnmm.FOLK1A", "cnmm", "folk1a", new[] { "omrÅde", "tid", "folk", "folk_x" }, Metadata);

            Assert.AreEqual("cnmm.FOLK1A", source);
        }

        [TestMethod]
        [TestCategory("Unit")]
        [DataRow("område")]
        [DataRow("OMRÅDE")]
        [DataRow("Område")]
        public void Build_WithAColumnCreatedWithQuotes_GivesItTheMetadataName(string realName)
        {
            var source = PostgresDataTableSource.Build("cnmm.FOLK1A", "cnmm", "folk1a", new[] { realName, "tid", "folk" }, Metadata);

            Assert.AreEqual("(SELECT \"" + realName + "\" AS OMRÅDE, \"tid\", \"folk\" FROM \"cnmm\".\"folk1a\")", source);
        }

        [TestMethod]
        [TestCategory("Unit")]
        public void Build_WithLowerCaseMetadata_UsesTheMetadataSpelling()
        {
            var source = PostgresDataTableSource.Build("cnmm.FOLK1A", "cnmm", "folk1a", new[] { "OMRÅDE", "tid" }, new[] { "område", "tid" });

            Assert.AreEqual("(SELECT \"OMRÅDE\" AS område, \"tid\" FROM \"cnmm\".\"folk1a\")", source);
        }

        [TestMethod]
        [TestCategory("Unit")]
        public void Build_WithATableCreatedWithQuotes_QuotesItsRealName()
        {
            var source = PostgresDataTableSource.Build("cnmm.FOLK1A", "cnmm", "FOLK1A", new[] { "tid", "folk" }, Metadata);

            Assert.AreEqual("\"cnmm\".\"FOLK1A\"", source);
        }

        [TestMethod]
        [TestCategory("Unit")]
        public void Build_WithAColumnTheSqlDoesNotUse_KeepsItsRealName()
        {
            var source = PostgresDataTableSource.Build("cnmm.FOLK1A", "cnmm", "folk1a", new[] { "OMRÅDE", "Extra" }, Metadata);

            Assert.AreEqual("(SELECT \"OMRÅDE\" AS OMRÅDE, \"Extra\" FROM \"cnmm\".\"folk1a\")", source);
        }

        [TestMethod]
        [TestCategory("Unit")]
        public void Build_WithoutASchema_LeavesItOut()
        {
            var source = PostgresDataTableSource.Build("FOLK1A", null, "folk1a", new[] { "område" }, Metadata);

            Assert.AreEqual("(SELECT \"område\" AS OMRÅDE FROM \"folk1a\")", source);
        }

        [TestMethod]
        [TestCategory("Unit")]
        [DataRow("OMRÅDE", "omrÅde")]
        [DataRow("Tid", "tid")]
        [DataRow("folk_x", "folk_x")]
        public void Fold_ChangesOnlyAToZ(string name, string folded)
        {
            Assert.AreEqual(folded, PostgresDataTableSource.Fold(name));
        }

        [TestMethod]
        [TestCategory("Unit")]
        public void Quote_DoublesQuotes()
        {
            Assert.AreEqual("\"a\"\"b\"", PostgresDataTableSource.Quote("a\"b"));
        }

        [TestMethod]
        [TestCategory("Unit")]
        public void GetDataTableSource_WithAnotherDatabase_IsTheTableItself()
        {
            using var command = new PxSqlCommandForTempTables("MSSQL", "SQL", "Server=localhost;Database=cnmm");

            Assert.AreEqual("cnmm.FOLK1A", command.GetDataTableSource("cnmm.FOLK1A", new List<string>(Metadata)));
        }
    }
}
