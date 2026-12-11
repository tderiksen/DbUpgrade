using DbUpgrade.Core;
using DbUpgrade.Polaris;
using DbUpgrade.Polaris.Changes;
using Microsoft.Win32;
using System.Reflection;

namespace DbUpgrade.Tests;

[TestClass]
public class BuildXmlChangeSetTests
{
    [TestMethod]
    public void Build_XmlChangeSet_And_Validate()
    {
        var changeSetPath = Path.Combine(AppContext.BaseDirectory, "Build_XmlChangeSet_And_Validate.xml");
        var registry = ChangeRegistry.FromAssembly(Assembly.Load("DbUpgrade.Polaris"));
        var changeSet = new XmlChangeSet(changeSetPath, registry);
        var changes = changeSet.Build();
        Assert.HasCount(3, changes);
        StringAssert.Contains(changes[0].Name, "Add entry [Test||||3] to lookup table TestTabelEt (2023-01-01 - 2027-01-01)");
        StringAssert.Contains(changes[1].Name, "Add entry [|Test||10|] to lookup table TestTabelTo (2023-01-01 - )");
        StringAssert.Contains(changes[2].Name, "Add entry [||Test||] to lookup table TestTabelTre ( - 2027-01-01)");
        var entries = changes.Cast<AddLookupTableEntry>().ToList();
        Assert.AreEqual(10, entries[0].Value);
        Assert.AreEqual(6, entries[1].Value);
        Assert.AreEqual(4, entries[2].Value);
    }
    [TestMethod]
    public void Build_Missing_Value_XmlChangeSet_To_Get_Exception()
    {
        var changeSetPath = Path.Combine(AppContext.BaseDirectory, "Build_Missing_Value_XmlChangeSet_To_Get_Exception.xml");
        var registry = ChangeRegistry.FromAssembly(Assembly.Load("DbUpgrade.Polaris"));
        var changeSet = new XmlChangeSet(changeSetPath, registry);
        var exception = Assert.ThrowsExactly<ChangeDefinitionException>(changeSet.Build);
    }
    [TestMethod]
    public void Build_Missing_TableName_XmlChangeSet_To_Get_Exception()
    {
        var changeSetPath = Path.Combine(AppContext.BaseDirectory, "Build_Missing_TableName_XmlChangeSet_To_Get_Exception.xml");
        var registry = ChangeRegistry.FromAssembly(Assembly.Load("DbUpgrade.Polaris"));
        var changeSet = new XmlChangeSet(changeSetPath, registry);
        var exception = Assert.ThrowsExactly<ChangeDefinitionException>(changeSet.Build);
    }
}