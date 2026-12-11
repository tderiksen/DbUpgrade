using DbUpgrade.Core;
using DbUpgrade.Core.Changes;
using DbUpgrade.Polaris.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Xml.Linq;

namespace DbUpgrade.Polaris.Changes;

internal class AddLookupTableEntry : IDatabaseChange, IDatabaseChangeXmlRegister
{

    public string Name => FormattableString.Invariant($"Add entry [{Key1}|{Key2}|{Key3}|{ContinuousKey1}|{ContinuousKey2}] to lookup table {TableName} ({StartDate:yyyy-MM-dd} - {EndDate:yyyy-MM-dd})");
    private string TableName { get; }
    private DateTime? StartDate { get; }
    private DateTime? EndDate { get; }
    private string? Key1 { get; }
    private string? Key2 { get; }
    private string? Key3 { get; }
    private decimal? ContinuousKey1 { get; }
    private decimal? ContinuousKey2 { get; }
    internal decimal Value { get; }

    private AddLookupTableEntry(string tableName, DateTime? startDate, DateTime? endDate, string? key1, string? key2, string? key3, decimal? continuousKey1, decimal? continuousKey2, decimal value)
    {
        TableName = tableName; StartDate = startDate; EndDate = endDate; Key1 = key1; Key2 = key2; Key3 = key3; ContinuousKey1 = continuousKey1; ContinuousKey2 = continuousKey2; Value = value;

    }

    public (bool CanApply, string? Reason) CanApply(DbContext ctx)
    {
        var periods = FindPeriods(ctx);
        if (periods is null || periods.Count == 0)
            return (false, $"Lookup table {TableName} not found, or its latest version has no validity periods within ({StartDate} - {EndDate})");

        var periodIds = periods.Select(p => p.Id).ToList();
        var entryExists = ctx.Set<LookupTableEntry>().Any(e => periodIds.Contains(e.ValidityPeriodId)
            && e.Key1 == Key1 && e.Key2 == Key2 && e.Key3 == Key3
            && e.ContinuousKey1 == ContinuousKey1 && e.ContinuousKey2 == ContinuousKey2);
        return entryExists
            ? (false, $"An entry with these keys already exists in a validity period of lookup table {TableName}")
            : (true, null);
    }

    private List<LookupTableValidityPeriod>? FindPeriods(DbContext ctx)
    {
        var lookuptable = ctx.Set<LookupTable>().Where(t => t.TableName == TableName);
        var latestVersion = ctx.Set<LookupTableVersion>()
            .Where(v => lookuptable.Any(t => t.Id == v.TableId))
            .OrderByDescending(v => v.CreationTransactionId).ThenByDescending(v => v.Order)
            .FirstOrDefault();
        if (latestVersion is null) return null;
        return ctx.Set<LookupTableValidityPeriod>().Where(p =>
            p.TableVersionId == latestVersion.Id && (StartDate == null || p.StartDate >= StartDate) && (EndDate == null || p.EndDate <= EndDate)).ToList();
    }

    public void Apply(DbContext ctx)
    {
        var periods = FindPeriods(ctx)!;
        foreach (var period in periods)
        {
            ctx.Set<LookupTableEntry>().Add(new LookupTableEntry
            {
                ValidityPeriodId = period.Id,
                Key1 = Key1,
                Key2 = Key2,
                Key3 = Key3,
                ContinuousKey1 = ContinuousKey1,
                ContinuousKey2 = ContinuousKey2,
                Value = Value
            });
        }
        ctx.SaveChanges();
    }

    public static void Register(ChangeRegistry registry)
    => registry.Register("addLookupTableEntry", ReadEntries);

    private static List<IDatabaseChange> ReadEntries(XElement element)
    {
        var changes = new List<IDatabaseChange>();
        var tables = element.Elements("LookupTable").ToList();
        if (tables.Count == 0) throw new ChangeDefinitionException("no lookup tables defined");
        foreach ( var table in tables)
        {
            var tableName = (string?)table.Element("TableName");
            if (string.IsNullOrWhiteSpace(tableName))
                throw new ChangeDefinitionException("a LookupTable within addLookupTableEntry has no TableName");
            var periods = table.Elements("LookupTableValidityPeriod").ToList();
            if(periods.Count==0) throw new ChangeDefinitionException($"no LookupTableValidityPeriods defined for LookupTable {tableName}");
            foreach (var period in periods)
            {
                var startDate = OptionalDate(period, "StartDate", tableName);
                var endDate = OptionalDate(period, "EndDate", tableName);
                var entries = period.Element("LookupTableEntrys")?.Elements("LookupTableEntry").ToList() ?? [];
                if (entries.Count == 0) throw new ChangeDefinitionException($"no LookupTableEntries defined for one of the LookupTableValidityPeriods defined for LookupTable {tableName}");
                changes.AddRange(
                    entries.Select(t => (IDatabaseChange)new AddLookupTableEntry(
                        tableName,
                        startDate,
                        endDate,
                        (string?)t.Element("Key1"),
                        (string?)t.Element("Key2"),
                        (string?)t.Element("Key3"),
                        Number(t, "ContinuousKey1"),
                        Number(t, "ContinuousKey2"),
                        Number(t, "Value") ?? throw new ChangeDefinitionException($"{t.Name.LocalName}: Value is missing"))).ToList());
            }
        }
        return changes;
    }

    private static decimal? Number(XElement table, string name) //Use Number function instead of (decimal?) to ensure our ChangeDefinitionException is thrown and thereby caught in ChangeSet
    {
        var text = (string?)table.Element(name);
        if (text is null) return null;
        return decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v)
            ? v
            : throw new ChangeDefinitionException($"{table.Name.LocalName}: {name} '{text}' is not a number");
    }

    private static DateTime? OptionalDate(XElement period, string name, string tableName)
    {
        var element = period.Element(name)
            ?? throw new ChangeDefinitionException($"{name} is missing in a LookupTableValidityPeriod for LookupTable {tableName}");
        return string.IsNullOrWhiteSpace(element.Value) ? null : Date(period, name, tableName);
    }

    private static DateTime Date(XElement period, string name, string tableName)
    {
        var text = (string?)period.Element(name)
            ?? throw new ChangeDefinitionException($"{name} is missing in a LookupTableValidityPeriod for LookupTable {tableName}");
        return DateTime.TryParseExact(text, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date
            : throw new ChangeDefinitionException($"{name} '{text}' in LookupTable {tableName} is not a date (yyyy-MM-dd)");
    }
}

public class LookupTable : IEntity { public Guid Id { get; set; } public string TableName { get; set; } = null!; }

public class LookupTableVersion : IEntity
{
    public Guid Id { get; set; }
    public Guid TableId { get; set; }
    public long CreationTransactionId { get; set; }
    public long Order { get; set; }
}

public class LookupTableValidityPeriod : IEntity
{
    public Guid Id { get; set; }
    public Guid TableVersionId { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
}

public class LookupTableEntry : IEntity
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ValidityPeriodId { get; set; }
    public string? Key1 { get; set; }
    public string? Key2 { get; set; }
    public string? Key3 { get; set; }
    public decimal? ContinuousKey1 { get; set; }
    public decimal? ContinuousKey2 { get; set; }
    public decimal Value { get; set; }
}

