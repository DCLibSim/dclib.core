namespace DCLib.Core.Data.Sqlite;

using System.Collections.Immutable;
using DCLib.Core.Data.Types;
using Microsoft.Data.Sqlite;
using Reading;
using Schema;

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
            Mode = SqliteOpenMode.ReadOnly,
            // One-shot read: pooling would keep the file handle open after disposal, which blocks replacing or deleting the database.
            Pooling = false
        }.ToString();

        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction(deferred: true);

        var rows = new List<CardRow>();
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = $"""
                SELECT {SqliteSchema.SetId}, {SqliteSchema.Cards.CardType}, {SqliteSchema.Cards.DigimonColour},
                       {SqliteSchema.Cards.OptionColour}, {SqliteSchema.Cards.CardName}, {SqliteSchema.Cards.PlayCost},
                       {SqliteSchema.Cards.UseCost}, {SqliteSchema.Cards.Dp}, {SqliteSchema.Cards.Level}
                FROM {SqliteSchema.Cards.Table}
                ORDER BY {SqliteSchema.SetId};
                """;

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new CardRow(
                    reader.GetString(0),
                    (CardTypes)reader.ReadInteger<int>(1),
                    (Colour)reader.ReadInteger<int>(2),
                    (Colour)reader.ReadInteger<int>(3),
                    reader.ReadInteger<int>(4),
                    reader.ReadInteger<short>(5),
                    reader.ReadInteger<short>(6),
                    reader.ReadInteger<int>(7),
                    reader.ReadInteger<int>(8)));
            }
        }

        var cardSetIds = rows.Select(static row => row.SetId).ToHashSet(StringComparer.Ordinal);
        var aliases = CardCollectionReader.Read(
            connection,
            transaction,
            cardSetIds,
            SqliteSchema.CardAliases.Table,
            SqliteSchema.CardAliases.AliasId,
            static (reader, ordinal) => reader.ReadInteger<int>(ordinal));
        var traits = CardCollectionReader.Read(
            connection,
            transaction,
            cardSetIds,
            SqliteSchema.CardTraits.Table,
            SqliteSchema.CardTraits.Trait,
            static (reader, ordinal) => new Trait(reader.ReadInteger<ushort>(ordinal)));
        var archetypes = CardCollectionReader.Read(
            connection,
            transaction,
            cardSetIds,
            SqliteSchema.CardArchetypes.Table,
            SqliteSchema.CardArchetypes.Archetype,
            static (reader, ordinal) => new Archetype(reader.ReadInteger<ushort>(ordinal)));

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
}
