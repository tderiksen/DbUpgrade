using DbUpgrade.Core;
using DbUpgrade.Core.Changes;
using DbUpgrade.Core.Log;
using Microsoft.EntityFrameworkCore;

namespace DbUpgrade.Core;
public class ChangeExecutor<TLog>(DbContext ctx) where TLog : IChangeLog
{
    public List<string> Execute(ChangeSet changeSet)
    {
        var results = new List<string>();
        foreach (var change in changeSet.Build())
        {
            var logName = $"{changeSet.Version}/{change.Name}";

            if (TLog.HasRun(ctx, logName))
            {
                results.Add($"Change is already logged: {logName}");
                continue;
            }
            var (canApply, reason) = change.CanApply(ctx);
            if (!canApply)
            {
                results.Add($"Change cannot be applied: {logName}. Reason: {reason}");
                continue;
            }
            try
            {
                using var transaction = ctx.Database.BeginTransaction();
                TLog.MarkStarted(ctx, logName);
                change.Apply(ctx);
                TLog.MarkFinished(ctx, logName);
                transaction.Commit();
            }
            catch (Exception ex)
            {
                ctx.ChangeTracker.Clear();
                results.Add($"Failed: {logName}. {ex.Message}");
                break;
            }
            results.Add($"Applied change: {logName}");
        }
        return results;
    }
}
