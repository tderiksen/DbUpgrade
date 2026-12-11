using Microsoft.EntityFrameworkCore;

namespace DbUpgrade.Core.Changes
{
    public interface IDatabaseChange
    {
        string Name { get; }
        (bool CanApply, string? Reason) CanApply(DbContext ctx);
        void Apply(DbContext ctx);
    }
}
