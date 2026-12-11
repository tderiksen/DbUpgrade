namespace DbUpgrade.Polaris.Log;

using DbUpgrade.Core.Log;
using DbUpgrade.Polaris.Database;
using Microsoft.EntityFrameworkCore;

public class ScriptChangeLog() : IChangeLog, IEntity
{
    public Guid Id { get; set; }
    public required string ScriptName { get; set; }
    public DateTime LastRunDate { get; set; }
    public DateTime? FinishedDate { get; set; }
    public static bool HasRun(DbContext ctx, string name)
    {
       return ctx.Set<ScriptChangeLog>().Where(x => x.ScriptName == name).Where(x => x.FinishedDate != null).Any();
    }

    public static void MarkStarted(DbContext ctx, string name)
    {
        var log = ctx.Set<ScriptChangeLog>().FirstOrDefault(x => x.ScriptName == name);
        if (log is null)
            ctx.Set<ScriptChangeLog>().Add(new ScriptChangeLog { Id = Guid.NewGuid(), ScriptName = name, LastRunDate = DateTime.Now });
        else
        {
            log.LastRunDate = DateTime.Now;
            log.FinishedDate = null;
        }
        ctx.SaveChanges();
    }

    public static void MarkFinished(DbContext ctx, string name)
    {
        var log = ctx.Set<ScriptChangeLog>().FirstOrDefault(x => x.ScriptName == name);
        if (log is null)
            throw new InvalidOperationException("Attempted to mark finished date for change not found in log");
        else
        {
            log.FinishedDate = DateTime.Now;
        }
        ctx.SaveChanges();
    }
}
