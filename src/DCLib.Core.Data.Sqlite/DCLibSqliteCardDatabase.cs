namespace DCLib.Core.Data.Sqlite;

using Connections;
using Microsoft.Data.Sqlite;

/// <summary>
/// Owns an open SQLite connection and composes database readers and writers over it.
/// </summary>
public sealed class DCLibSqliteCardDatabase : IAsyncDisposable
{
    private readonly DCLibSqliteConnectionSession connectionSession;

    private DCLibSqliteCardDatabase(SqliteConnection connection)
    {
        connectionSession = new DCLibSqliteConnectionSession(connection);
        Cards = new DCLibSqliteCardReader(connectionSession);
    }

    /// <summary>
    /// The reader composed over this database's open connection.
    /// </summary>
    public DCLibSqliteCardReader Cards { get; }

    /// <summary>
    /// Opens a database in read-only mode and keeps its connection open until this instance is disposed.
    /// </summary>
    /// <param name="databasePath">The path to the SQLite database file.</param>
    /// <param name="cancellationToken">A token that can cancel opening the connection.</param>
    /// <returns>A database session that owns the open connection.</returns>
    /// <exception cref="ArgumentException"><paramref name="databasePath"/> is null, empty, or whitespace.</exception>
    /// <exception cref="SqliteException">The database cannot be opened.</exception>
    public static async Task<DCLibSqliteCardDatabase> OpenReadOnlyAsync(
        string databasePath,
        CancellationToken cancellationToken = default)
    {
        return await OpenAsync(databasePath, DCLibSqliteDatabaseAccessMode.ReadOnly, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Opens an existing database with the requested access and keeps its connection open until this instance is disposed.
    /// </summary>
    /// <param name="databasePath">The path to the SQLite database file.</param>
    /// <param name="accessMode">Whether to open read-only or permit writes. Defaults to read-only.</param>
    /// <param name="cancellationToken">A token that can cancel opening the connection.</param>
    /// <returns>A database session that owns the open connection.</returns>
    /// <exception cref="ArgumentException"><paramref name="databasePath"/> is null, empty, or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="accessMode"/> is not supported.</exception>
    /// <exception cref="SqliteException">The database cannot be opened.</exception>
    public static async Task<DCLibSqliteCardDatabase> OpenAsync(
        string databasePath,
        DCLibSqliteDatabaseAccessMode accessMode = DCLibSqliteDatabaseAccessMode.ReadOnly,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = accessMode switch
            {
                DCLibSqliteDatabaseAccessMode.ReadOnly => SqliteOpenMode.ReadOnly,
                DCLibSqliteDatabaseAccessMode.ReadWrite => SqliteOpenMode.ReadWrite,
                _ => throw new ArgumentOutOfRangeException(nameof(accessMode), accessMode, "Unsupported database access mode.")
            },
            Pooling = false
        }.ToString();
        var connection = new SqliteConnection(connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);
            return new DCLibSqliteCardDatabase(connection);
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>
    /// Closes the connection owned by this database session.
    /// </summary>
    /// <returns>A task that completes when the connection is closed.</returns>
    public ValueTask DisposeAsync() => connectionSession.DisposeAsync();
}
