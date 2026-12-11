using DbUpgrade.Core;
using DbUpgrade.Core.Changes;
using DbUpgrade.Core.Log;
using DbUpgrade.Polaris.Changes;
using DbUpgrade.Polaris.Database;
using DbUpgrade.Polaris.Log;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using Microsoft.EntityFrameworkCore.Storage;
using System.Reflection;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace DbUpgrade.Tests;

[TestClass]
public class TestOnFakeDatabase
{
    private sealed class TestDatabase(SqliteConnection connection) : SqlServerDatabase("")
    {
        protected override void OnConfiguring(DbContextOptionsBuilder options) => options.UseSqlite(connection); //connects the context to an sqlite database. https://medium.com/@Unbalanced-Tree/in-memory-database-with-sqlite-b60d2a9b3b7e
    }
    TestDatabase database;
    SqliteConnection connection;
    LookupTableValidityPeriod firstPeriod;
    LookupTableValidityPeriod secondPeriod;
    LookupTableValidityPeriod thirdPeriod;


    [TestInitialize] //Runs before every test https://learn.microsoft.com/en-us/previous-versions/visualstudio/visual-studio-2012/ms245572(v=vs.110)/
    public void CreateDatabaseWithLookupTable()
    {
        connection = new SqliteConnection("DataSource=:memory:"); //Create an in-memory database: https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/in-memory-databases
        connection.Open(); //opens the database
        database = new TestDatabase(connection); //creates database
        database.Database.EnsureCreated(); //Opretter tabellerne fra EF contexten hvis de ikke allerede findes.
        var table = new LookupTable { Id = Guid.NewGuid(), TableName = "TestTabel" };
        var tableVersion = new LookupTableVersion { Id = Guid.NewGuid(), TableId = table.Id, CreationTransactionId = 1, Order = 1 };
        firstPeriod = new LookupTableValidityPeriod { Id = Guid.NewGuid(), TableVersionId = tableVersion.Id, StartDate = new DateTime(2000, 01, 01), EndDate = new DateTime(2025, 12, 31) };
        secondPeriod = new LookupTableValidityPeriod { Id = Guid.NewGuid(), TableVersionId = tableVersion.Id, StartDate = new DateTime(2026, 01, 01), EndDate = new DateTime(2026, 05, 31) };
        thirdPeriod = new LookupTableValidityPeriod { Id = Guid.NewGuid(), TableVersionId = tableVersion.Id, StartDate = new DateTime(2026, 06, 01), EndDate = new DateTime(3000, 01, 01) };
        var entryInFirstPeriod = new LookupTableEntry { Id = Guid.NewGuid(), ValidityPeriodId = firstPeriod.Id, Key1 = "Test", Value = 1 };
        var entryInSecondPeriod = new LookupTableEntry { Id = Guid.NewGuid(), ValidityPeriodId = secondPeriod.Id, Key1 = "Test", Value = 2 };
        var entryInThirdPeriod = new LookupTableEntry { Id = Guid.NewGuid(), ValidityPeriodId = thirdPeriod.Id, Key1 = "Test", Value = 3 };
        database.AddRange(table, tableVersion, firstPeriod, secondPeriod, thirdPeriod, entryInFirstPeriod, entryInSecondPeriod, entryInThirdPeriod);
        database.SaveChanges();
    }
    [TestCleanup] //runs after every test. https://learn.microsoft.com/en-us/dotnet/api/microsoft.visualstudio.testtools.unittesting.testcleanupattribute?view=mstest-net-4.4
    public void DisposeDatabase()
    {
        database.Dispose();
        connection.Dispose();
    }

    [TestMethod]
    public void Add_Lookup_Table_Entry_With_Offsetting_Period_And_Validate_Database_Looks_Correct()
    {
        var executor = new ChangeExecutor<ScriptChangeLog>(database);
        var changeSetPath = Path.Combine(AppContext.BaseDirectory, "Add_Lookup_Table_Entry_With_Offsetting_Period.xml");
        var registry = ChangeRegistry.FromAssembly(Assembly.Load("DbUpgrade.Polaris"));
        var changeSet = new XmlChangeSet(changeSetPath, registry);
        executor.Execute(changeSet);
        var entriesInFirstPeriod = database.Set<LookupTableEntry>().Where(e => e.ValidityPeriodId == firstPeriod.Id);
        Assert.AreEqual(1, entriesInFirstPeriod.Count());
        var entriesInSecondPeriod = database.Set<LookupTableEntry>().Where(e => e.ValidityPeriodId == secondPeriod.Id);
        Assert.AreEqual(2, entriesInSecondPeriod.Count());
        Assert.AreEqual(true, entriesInSecondPeriod.Where(e => e.Key1 == "TestNy").Where(e => e.Value == 10).Any());
        var entriesInThirdPeriod = database.Set<LookupTableEntry>().Where(e => e.ValidityPeriodId == thirdPeriod.Id);
        Assert.AreEqual(2, entriesInThirdPeriod.Count());
        Assert.AreEqual(true, entriesInThirdPeriod.Where(e => e.Key1 == "TestNy").Where(e => e.Value == 6).Any());
        Assert.AreEqual(2, database.Set<ScriptChangeLog>().Where(s => s.ScriptName != null).Where(s => s.FinishedDate != null).Count());
    }
    [TestMethod]
    public void Try_Adding_Lookup_Table_With_Existing_Key_And_Validate_No_Changes()
    {
        var executor = new ChangeExecutor<ScriptChangeLog>(database);
        var changeSetPath = Path.Combine(AppContext.BaseDirectory, "Try_Adding_Lookup_Table_With_Existing_Key_And_Validate_No_Changes.xml");
        var registry = ChangeRegistry.FromAssembly(Assembly.Load("DbUpgrade.Polaris"));
        var changeSet = new XmlChangeSet(changeSetPath, registry);
        var results = executor.Execute(changeSet);
        StringAssert.Contains(results[0], "Change cannot be applied: 26.4/Add entry [Test||||] to lookup table TestTabel (2000-01-01 - 3000-01-01). Reason: An entry with these keys already exists in a validity period of lookup table TestTabel");
        var entriesInFirstPeriod = database.Set<LookupTableEntry>().Where(e => e.ValidityPeriodId == firstPeriod.Id);
        Assert.AreEqual(1, entriesInFirstPeriod.Count());
        Assert.AreEqual(false, entriesInFirstPeriod.Where(e => e.Key1 == "Test").Where(e=>e.Value == 10).Any());
        var entriesInSecondPeriod = database.Set<LookupTableEntry>().Where(e => e.ValidityPeriodId == secondPeriod.Id);
        Assert.AreEqual(1, entriesInSecondPeriod.Count());
        Assert.AreEqual(false, entriesInSecondPeriod.Where(e => e.Key1 == "Test").Where(e => e.Value == 10).Any());
        var entriesInThirdPeriod = database.Set<LookupTableEntry>().Where(e => e.ValidityPeriodId == thirdPeriod.Id);
        Assert.AreEqual(1, entriesInThirdPeriod.Count());
        Assert.AreEqual(false, entriesInThirdPeriod.Where(e => e.Key1 == "Test").Where(e => e.Value == 10).Any());
    }
    [TestMethod]
    public void Try_Apply_Same_ChangeSet_Twice_And_Validate_Change_Only_Applied_Once()
    {
        var executor = new ChangeExecutor<ScriptChangeLog>(database);
        var changeSetPath = Path.Combine(AppContext.BaseDirectory, "Try_Apply_Same_ChangeSet_Twice_And_Validate_Change_Only_Applied_Once.xml");
        var registry = ChangeRegistry.FromAssembly(Assembly.Load("DbUpgrade.Polaris"));
        var changeSet = new XmlChangeSet(changeSetPath, registry);
        executor.Execute(changeSet);
        var results = executor.Execute(changeSet);
        StringAssert.Contains(results[0], "Change is already logged: 26.4/Add entry [TestNy||||] to lookup table TestTabel (2000-01-01 - 2025-12-31)");
        var entriesInFirstPeriod = database.Set<LookupTableEntry>().Where(e => e.ValidityPeriodId == firstPeriod.Id);
        Assert.AreEqual(2, entriesInFirstPeriod.Count());
        Assert.AreEqual(1, entriesInFirstPeriod.Where(e => e.Key1 == "TestNy").Where(e => e.Value == 10).Count());
    }
    [TestMethod]
    public void Try_And_Apply_Same_Lookup_Table_Entrance_Twice_With_OffSetting_Periods_And_Validate_Change_Only_Applied_Once()
    {
        var executor = new ChangeExecutor<ScriptChangeLog>(database);
        var changeSetPath = Path.Combine(AppContext.BaseDirectory, "Try_And_Apply_Same_Lookup_Table_Entrance_Twice_With_OffSetting_Periods_And_Validate_Change_Only_Applied_Once.xml");
        var registry = ChangeRegistry.FromAssembly(Assembly.Load("DbUpgrade.Polaris"));
        var changeSet = new XmlChangeSet(changeSetPath, registry);
        var results = executor.Execute(changeSet);
        StringAssert.Contains(results[1], "Change cannot be applied: 26.4/Add entry [TestNy||||] to lookup table TestTabel (2000-01-01 - 2026-01-01). Reason: An entry with these keys already exists in a validity period of lookup table TestTabel");
        var entriesInFirstPeriod = database.Set<LookupTableEntry>().Where(e => e.ValidityPeriodId == firstPeriod.Id);
        Assert.AreEqual(2, entriesInFirstPeriod.Count());
        Assert.AreEqual(1, entriesInFirstPeriod.Where(e => e.Key1 == "TestNy").Where(e => e.Value == 10).Count());
    }
    private sealed class MarkFinishedFailsLog : IChangeLog
    {
        public static bool HasRun(DbContext ctx, string id) => ScriptChangeLog.HasRun(ctx, id);
        public static void MarkStarted(DbContext ctx, string id) => ScriptChangeLog.MarkStarted(ctx, id);
        public static void MarkFinished(DbContext ctx, string id) => throw new InvalidOperationException("MarkFinished failed");
    }
    [TestMethod]
    public void Execute_MarkFinished_Throws_Rolls_Back_Change_And_Log()
    {
        var executor = new ChangeExecutor<MarkFinishedFailsLog>(database);
        var changeSetPath = Path.Combine(AppContext.BaseDirectory, "Execute_MarkFinished_Throws_Rolls_Back_Change_And_Log.xml");
        var registry = ChangeRegistry.FromAssembly(Assembly.Load("DbUpgrade.Polaris"));
        var changeSet = new XmlChangeSet(changeSetPath, registry);
        var result = executor.Execute(changeSet);
        StringAssert.Contains(result[0], "Failed: 26.4/Add entry [TestNy||||] to lookup table TestTabel (2000-01-01 - 3000-01-01). MarkFinished failed");
        Assert.AreEqual(0, database.Set<ScriptChangeLog>().Count());
        var entriesInFirstPeriod = database.Set<LookupTableEntry>().Where(e => e.ValidityPeriodId == firstPeriod.Id);
        Assert.AreEqual(1, entriesInFirstPeriod.Count());
        Assert.AreEqual(false, entriesInFirstPeriod.Where(e => e.Key1 == "TestNy").Where(e => e.Value == 10).Any());
        var entriesInSecondPeriod = database.Set<LookupTableEntry>().Where(e => e.ValidityPeriodId == secondPeriod.Id);
        Assert.AreEqual(1, entriesInSecondPeriod.Count());
        Assert.AreEqual(false, entriesInSecondPeriod.Where(e => e.Key1 == "TestNy").Where(e => e.Value == 10).Any());
        var entriesInThirdPeriod = database.Set<LookupTableEntry>().Where(e => e.ValidityPeriodId == thirdPeriod.Id);
        Assert.AreEqual(1, entriesInThirdPeriod.Count());
        Assert.AreEqual(false, entriesInThirdPeriod.Where(e => e.Key1 == "TestNy").Where(e => e.Value == 10).Any());
    }
}