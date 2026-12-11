using Microsoft.EntityFrameworkCore;

namespace DbUpgrade.Core.Log;
public interface IChangeLog
{
    static abstract bool HasRun(DbContext ctx, string id);

    static abstract void MarkStarted(DbContext ctx, string id);

    static abstract void MarkFinished(DbContext ctx, string id);
}
