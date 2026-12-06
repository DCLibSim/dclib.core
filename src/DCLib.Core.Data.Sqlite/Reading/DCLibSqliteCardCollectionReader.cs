namespace DCLib.Core.Data.Sqlite.Reading;

using Microsoft.Data.Sqlite;
using Schema;

/// <summary>
/// Reads the tables that hold a set of values per card (aliases, traits and archetypes).
/// </summary>
internal static class DCLibSqliteCardCollectionReader
{
    /// <summary>
    /// Asynchronously reads every row of a table that links values to cards through the <c>SetId</c> column.
    /// </summary>
    /// <typeparam name="T">The type of one value.</typeparam>
    /// <param name="connection">The open connection.</param>
    /// <param name="transaction">The transaction the read belongs to.</param>
    /// <param name="cardSetIds">The set ids of all cards, used to reject rows for cards that do not exist.</param>
    /// <param name="tableName">The table to read, taken from <see cref="DCLibSqliteSchema"/>.</param>
    /// <param name="valueColumn">The column that holds the value, taken from <see cref="DCLibSqliteSchema"/>.</param>
    /// <param name="readValue">Reads the value from the given column ordinal.</param>
    /// <param name="filter">Limits the read to some cards, or null to read every row.</param>
    /// <param name="cancellationToken">A token that can cancel the read.</param>
    /// <returns>The values of each card, keyed by set id. Cards without any value have no entry.</returns>
    /// <exception cref="InvalidDataException">A row refers to a card that does not exist.</exception>
    public static async Task<Dictionary<string, HashSet<T>>> ReadAsync<T>(
        SqliteConnection connection,
        SqliteTransaction transaction,
        IReadOnlySet<string> cardSetIds,
        string tableName,
        string valueColumn,
        Func<SqliteDataReader, int, T> readValue,
        DCLibSqliteSetIdFilter? filter,
        CancellationToken cancellationToken)
    {
        var valuesByCard = new Dictionary<string, HashSet<T>>(StringComparer.Ordinal);
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = DCLibSqliteCardQueries.ReadCollection(tableName, valueColumn, filter);
        filter?.AddTo(command);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var setId = reader.GetString(0);
            if (!cardSetIds.Contains(setId))
            {
                throw new InvalidDataException(
                    $"Table '{tableName}' contains a row for unknown card '{setId}'.");
            }

            if (!valuesByCard.TryGetValue(setId, out var values))
            {
                values = [];
                valuesByCard.Add(setId, values);
            }

            values.Add(readValue(reader, 1));
        }

        return valuesByCard;
    }

    /// <summary>
    /// Reads every row of a table that links values to cards through the <c>SetId</c> column.
    /// </summary>
    /// <typeparam name="T">The type of one value.</typeparam>
    /// <param name="connection">The open connection.</param>
    /// <param name="transaction">The transaction the read belongs to.</param>
    /// <param name="cardSetIds">The set ids of all cards, used to reject rows for cards that do not exist.</param>
    /// <param name="tableName">The table to read, taken from <see cref="DCLibSqliteSchema"/>.</param>
    /// <param name="valueColumn">The column that holds the value, taken from <see cref="DCLibSqliteSchema"/>.</param>
    /// <param name="readValue">Reads the value from the given column ordinal.</param>
    /// <param name="filter">Limits the read to some cards, or null to read every row.</param>
    /// <returns>The values of each card, keyed by set id. Cards without any value have no entry.</returns>
    /// <exception cref="InvalidDataException">A row refers to a card that does not exist.</exception>
    public static Dictionary<string, HashSet<T>> Read<T>(
        SqliteConnection connection,
        SqliteTransaction transaction,
        IReadOnlySet<string> cardSetIds,
        string tableName,
        string valueColumn,
        Func<SqliteDataReader, int, T> readValue,
        DCLibSqliteSetIdFilter? filter = null)
    {
        var valuesByCard = new Dictionary<string, HashSet<T>>(StringComparer.Ordinal);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = DCLibSqliteCardQueries.ReadCollection(tableName, valueColumn, filter);
        filter?.AddTo(command);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var setId = reader.GetString(0);
            if (!cardSetIds.Contains(setId))
            {
                throw new InvalidDataException(
                    $"Table '{tableName}' contains a row for unknown card '{setId}'.");
            }

            if (!valuesByCard.TryGetValue(setId, out var values))
            {
                values = [];
                valuesByCard.Add(setId, values);
            }

            values.Add(readValue(reader, 1));
        }

        return valuesByCard;
    }
}
