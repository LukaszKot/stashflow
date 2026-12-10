using Microsoft.EntityFrameworkCore;

namespace Stashflow.Messaging.Tests.TestModule;

public sealed class TestModuleDbContext(DbContextOptions<TestModuleDbContext> options) : DbContext(options)
{
    public DbSet<Widget> Widgets => Set<Widget>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("testmodule");
        modelBuilder.Entity<Widget>().Property(widget => widget.Name).HasMaxLength(100);
        modelBuilder.ApplyOutbox();
        modelBuilder.ApplyInbox();
    }
}
