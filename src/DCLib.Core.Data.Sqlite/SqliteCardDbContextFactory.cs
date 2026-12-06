namespace DCLib.Core.Data.Sqlite;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

/// <summary>
/// Creates the card-data context for EF Core design-time commands.
/// </summary>
public sealed class SqliteCardDbContextFactory : IDesignTimeDbContextFactory<SqliteCardDbContext>
{
    /// <summary>
    /// Creates a context configured for the SQLite provider.
    /// </summary>
    /// <param name="args">Arguments supplied by the EF Core design-time tools.</param>
    /// <returns>A context configured for migration generation.</returns>
    public SqliteCardDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<SqliteCardDbContext>()
            .UseSqlite("Data Source=:memory:")
            .Options;

        return new SqliteCardDbContext(options);
    }
}
