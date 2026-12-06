namespace DCLib.Core.Data.Sqlite.Reading;

using System.Text.Json;
using Microsoft.Data.Sqlite;
using Schema;

/// <summary>
/// Limits a read to a set of card set ids. The ids travel as one JSON array parameter and are matched with SQLite's
/// <c>json_each</c>, so the number of ids is not limited by SQLite's cap on query parameters.
/// </summary>
internal sealed class DCLibSqliteSetIdFilter
{
    private const string ParameterName = "$setIds";

    private readonly string json;

    /// <summary>
    /// Creates a filter for the given set ids.
    /// </summary>
    /// <param name="setIds">The set ids to read. Matching is exact (case-sensitive).</param>
    public DCLibSqliteSetIdFilter(IReadOnlyCollection<string> setIds)
    {
        json = JsonSerializer.Serialize(setIds);
    }

    /// <summary>
    /// The <c>WHERE</c> clause to add to a query on a table that has a <c>SetId</c> column.
    /// </summary>
    /// <param name="filter">The filter, or null to read every row.</param>
    /// <returns>The clause, or an empty string when there is no filter.</returns>
    public static string WhereClause(DCLibSqliteSetIdFilter? filter) =>
        filter is null
            ? string.Empty
            : $"WHERE {DCLibSqliteSchema.SetId} IN (SELECT value FROM json_each({ParameterName}))";

    /// <summary>
    /// Supplies the filter's parameter to a command whose text uses <see cref="WhereClause"/>.
    /// </summary>
    /// <param name="command">The command to add the parameter to.</param>
    public void AddTo(SqliteCommand command)
    {
        command.Parameters.AddWithValue(ParameterName, json);
    }
}
