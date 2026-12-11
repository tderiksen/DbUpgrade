using DbUpgrade.Core;
using DbUpgrade.Polaris.Database;
using DbUpgrade.Polaris.Log;
using Microsoft.Extensions.Configuration;
using System.Reflection;
var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json")
    .Build();
var connectionString = config.GetConnectionString("Polaris") ?? throw new InvalidOperationException("No conectionstrung found");
var db = new SqlServerDatabase(connectionString);
var executor = new ChangeExecutor<ScriptChangeLog>(db);
var registry = ChangeRegistry.FromAssembly(Assembly.Load("DbUpgrade.Polaris"));
var changeSetPath = Path.Combine(AppContext.BaseDirectory, "Changeset.xml"); 
var changeSet = new XmlChangeSet(changeSetPath, registry) ?? throw new ChangeDefinitionException("No changeset found");
var results = executor.Execute(changeSet);
foreach (var result in results)
    Console.WriteLine(result);
return results.Any(r => r.StartsWith("Failed:")) ? 1 : 0;