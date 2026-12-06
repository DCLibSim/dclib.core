namespace DCLib.Core.Data.Sqlite;

using System.Collections.Immutable;
using DCLib.Core.Data.Types;
using Microsoft.Data.Sqlite;

/// <summary>
/// Reads card data from a SQLite database using the schema shipped with this library.
/// </summary>
public static class SqliteCardReader
{
    /// <summary>
    /// Reads all cards from a database opened in read-only mode.
    /// </summary>
    /// <param name="databasePath">The path to the SQLite database file.</param>
    /// <returns>The cards stored in the database.</returns>
    /// <exception cref="ArgumentException"><paramref name="databasePath"/> is null, empty, or whitespace.</exception>
    /// <exception cref="SqliteException">The database cannot be opened or does not contain the expected schema.</exception>
    /// <exception cref="InvalidDataException">A stored integer is outside the range of its corresponding data type.</exception>
    public static IReadOnlyList<Card> ReadAll(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadOnly
        }.ToString();

        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction(deferred: true);

        var rows = new List<CardRow>();
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                SELECT SetId, CardType, DigimonColour, OptionColour, CardName,
                       PlayCost, UseCost, Dp, Level
                FROM Cards
                ORDER BY SetId;
                """;

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new CardRow(
                    reader.GetString(0),
                    (CardTypes)ReadInt32(reader, 1),
                    (Colour)ReadInt32(reader, 2),
                    (Colour)ReadInt32(reader, 3),
                    ReadInt32(reader, 4),
                    ReadInt16(reader, 5),
                    ReadInt16(reader, 6),
                    ReadInt32(reader, 7),
                    ReadInt32(reader, 8)));
            }
        }

        var cardSetIds = rows.Select(static row => row.SetId).ToHashSet(StringComparer.Ordinal);
        var aliases = ReadCollection(connection, transaction, cardSetIds, "CardAliases", "AliasId", ReadInt32);
        var traits = ReadCollection(
            connection,
            transaction,
            cardSetIds,
            "CardTraits",
            "Trait",
            static (reader, ordinal) => new Trait(ReadUInt16(reader, ordinal)));
        var archetypes = ReadCollection(
            connection,
            transaction,
            cardSetIds,
            "CardArchetypes",
            "Archetype",
            static (reader, ordinal) => new Archetype(ReadUInt16(reader, ordinal)));

        var cards = new Card[rows.Count];
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            cards[index] = new Card
            {
                SetId = row.SetId,
                CardType = row.CardType,
                DigimonColour = row.DigimonColour,
                OptionColour = row.OptionColour,
                CardName = row.CardName,
                CardAliases = aliases.TryGetValue(row.SetId, out var cardAliases)
                    ? cardAliases.ToImmutableHashSet()
                    : ImmutableHashSet<int>.Empty,
                PlayCost = row.PlayCost,
                UseCost = row.UseCost,
                Dp = row.Dp,
                Level = row.Level,
                Traits = traits.TryGetValue(row.SetId, out var cardTraits)
                    ? cardTraits
                    : [],
                Archetypes = archetypes.TryGetValue(row.SetId, out var cardArchetypes)
                    ? cardArchetypes
                    : []
            };
        }

        transaction.Commit();
        return cards;
    }

    private static Dictionary<string, HashSet<T>> ReadCollection<T>(
        SqliteConnection connection,
        SqliteTransaction transaction,
        IReadOnlySet<string> cardSetIds,
        string tableName,
        string valueColumn,
        Func<SqliteDataReader, int, T> readValue)
    {
        var valuesByCard = new Dictionary<string, HashSet<T>>(StringComparer.Ordinal);
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = $"SELECT SetId, {valueColumn} FROM {tableName};";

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

    private static int ReadInt32(SqliteDataReader reader, int ordinal)
    {
        var value = reader.GetInt64(ordinal);
        if (value is < int.MinValue or > int.MaxValue)
        {
            throw new InvalidDataException(
                $"SQLite value '{value}' in column '{reader.GetName(ordinal)}' is outside the Int32 range.");
        }

        return (int)value;
    }

    private static short ReadInt16(SqliteDataReader reader, int ordinal)
    {
        var value = reader.GetInt64(ordinal);
        if (value is < short.MinValue or > short.MaxValue)
        {
            throw new InvalidDataException(
                $"SQLite value '{value}' in column '{reader.GetName(ordinal)}' is outside the Int16 range.");
        }

        return (short)value;
    }

    private static ushort ReadUInt16(SqliteDataReader reader, int ordinal)
    {
        var value = reader.GetInt64(ordinal);
        if (value is < ushort.MinValue or > ushort.MaxValue)
        {
            throw new InvalidDataException(
                $"SQLite value '{value}' in column '{reader.GetName(ordinal)}' is outside the UInt16 range.");
        }

        return (ushort)value;
    }

    private sealed record CardRow(
        string SetId,
        CardTypes CardType,
        Colour DigimonColour,
        Colour OptionColour,
        int CardName,
        short PlayCost,
        short UseCost,
        int Dp,
        int Level);
}
