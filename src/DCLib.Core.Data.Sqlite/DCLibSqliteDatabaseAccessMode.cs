namespace DCLib.Core.Data.Sqlite;

/// <summary>
/// The access level requested when opening a SQLite database session.
/// </summary>
public enum DcLibSqliteDatabaseAccessMode
{
    /// <summary>
    /// Open an existing database without allowing changes.
    /// </summary>
    ReadOnly,

    /// <summary>
    /// Open an existing database with permission to make changes.
    /// </summary>
    ReadWrite
}
