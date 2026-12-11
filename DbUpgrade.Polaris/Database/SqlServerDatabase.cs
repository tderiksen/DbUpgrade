using Microsoft.EntityFrameworkCore;

namespace DbUpgrade.Polaris.Database;

public class SqlServerDatabase(string connectionString) : DbContext
{
    protected override void OnConfiguring(DbContextOptionsBuilder options)
        => options.UseSqlServer(connectionString);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var assembly = typeof(SqlServerDatabase).Assembly;
        foreach (var entityType in assembly.GetTypes().Where(t => t is { IsClass: true, IsAbstract: false } && typeof(IEntity).IsAssignableFrom(t))) //IsAssignableFrom is true if it inherits from or implements IEntity.
            modelBuilder.Entity(entityType);
    }
}
