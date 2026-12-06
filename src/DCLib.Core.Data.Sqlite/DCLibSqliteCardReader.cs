namespace DCLib.Core.Data.Sqlite;

using System.Collections.Immutable;
using Connections;
using DCLib.Core.Data.Types;
using Microsoft.Data.Sqlite;
using Reading;
using Schema;

/// <summary>
/// Reads card data from a SQLite database using the schema shipped with this library.
/// </summary>
public sealed class DCLibSqliteCardReader
{
    /// <summary>
    /// A card with nothing set, used only to read the defaults <see cref="Card"/> declares for "no value". The database stores NULL
    /// for those, and the reader falls back to these so the value stays defined in <c>DCLib.Core.Data</c> alone.
    /// </summary>
    private static readonly Card CardDefaults = new() { SetId = string.Empty, CardType = 0, CardName = 0 };

    private readonly DCLibSqliteConnectionSession connectionSession;

    /// <summary>
    /// Creates a reader that uses a connection owned by its database session.
    /// </summary>
    /// <param name="connectionSession">The shared connection session.</param>
    internal DCLibSqliteCardReader(DCLibSqliteConnectionSession connectionSession)
    {
        this.connectionSession = connectionSession;
    }

    /// <summary>
    /// Reads one card from the connection owned by the database session.
    /// </summary>
    /// <param name="setId">The set id of the card to read.</param>
    /// <param name="cancellationToken">A token that can cancel the read.</param>
    /// <returns>The requested card.</returns>
    /// <exception cref="ArgumentException"><paramref name="setId"/> is null, empty, or whitespace.</exception>
    /// <exception cref="KeyNotFoundException">The card is not in the database.</exception>
    /// <exception cref="ObjectDisposedException">The database session has been disposed.</exception>
    public Task<Card> GetBySetIdAsync(string setId, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(setId);
        return connectionSession.ExecuteAsync(
            async (connection, token) =>
            {
                var cards = await ReadCardsAsync(connection, new DCLibSqliteSetIdFilter([setId]), token).ConfigureAwait(false);
                if (cards.Count == 0)
                {
                    throw new KeyNotFoundException($"Card '{setId}' was not found.");
                }

                return cards[0];
            },
            cancellationToken);
    }

    /// <summary>
    /// Reads cards with the requested set ids from the connection owned by the database session.
    /// </summary>
    /// <param name="setIds">The set ids to read. Duplicates are ignored, and matching is exact (case-sensitive).</param>
    /// <param name="cancellationToken">A token that can cancel the read.</param>
    /// <returns>The requested cards, ordered by set id. Empty if <paramref name="setIds"/> is empty.</returns>
    /// <exception cref="ArgumentException"><paramref name="setIds"/> contains a null, empty, or whitespace id.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="setIds"/> is null.</exception>
    /// <exception cref="KeyNotFoundException">One or more requested cards are missing.</exception>
    /// <exception cref="ObjectDisposedException">The database session has been disposed.</exception>
    public Task<IReadOnlyList<Card>> GetBySetIdsAsync(
        IEnumerable<string> setIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(setIds);

        var requested = setIds.ToHashSet(StringComparer.Ordinal);
        if (requested.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("A set id cannot be null, empty, or whitespace.", nameof(setIds));
        }

        if (requested.Count == 0)
        {
            return connectionSession.ExecuteAsync<IReadOnlyList<Card>>(
                static (_, _) => Task.FromResult<IReadOnlyList<Card>>([]),
                cancellationToken);
        }

        return connectionSession.ExecuteAsync<IReadOnlyList<Card>>(
            async (connection, token) =>
            {
                var cards = await ReadCardsAsync(connection, new DCLibSqliteSetIdFilter(requested), token).ConfigureAwait(false);
                if (cards.Count < requested.Count)
                {
                    var found = cards.Select(static card => card.SetId).ToHashSet(StringComparer.Ordinal);
                    var missing = requested.Where(id => !found.Contains(id)).Order(StringComparer.Ordinal);
                    throw new KeyNotFoundException($"Cards not found: {string.Join(", ", missing)}.");
                }

                return cards;
            },
            cancellationToken);
    }

    /// <summary>
    /// Reads every card from the connection owned by the database session.
    /// </summary>
    /// <param name="cancellationToken">A token that can cancel the read.</param>
    /// <returns>All cards ordered by set id.</returns>
    /// <exception cref="ObjectDisposedException">The database session has been disposed.</exception>
    public Task<IReadOnlyList<Card>> ReadAllAsync(CancellationToken cancellationToken = default)
    {
        return connectionSession.ExecuteAsync<IReadOnlyList<Card>>(
            async (connection, token) => await ReadCardsAsync(connection, filter: null, token).ConfigureAwait(false),
            cancellationToken);
    }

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
        return ReadCards(databasePath, filter: null);
    }

    /// <summary>
    /// Reads only the cards with the given set ids from a database opened in read-only mode.
    /// </summary>
    /// <param name="databasePath">The path to the SQLite database file.</param>
    /// <param name="setIds">The set ids of the cards to read. Duplicates are ignored, and matching is exact (case-sensitive).</param>
    /// <returns>The requested cards, ordered by set id. Empty if <paramref name="setIds"/> is empty.</returns>
    /// <exception cref="ArgumentException"><paramref name="databasePath"/> is null, empty, or whitespace, or <paramref name="setIds"/> contains a null, empty, or whitespace id.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="setIds"/> is null.</exception>
    /// <exception cref="KeyNotFoundException">One or more of the requested cards are not in the database. The message lists them all.</exception>
    /// <exception cref="SqliteException">The database cannot be opened or does not contain the expected schema.</exception>
    /// <exception cref="InvalidDataException">A stored integer is outside the range of its corresponding data type.</exception>
    public static IReadOnlyList<Card> Read(string databasePath, IEnumerable<string> setIds)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);
        ArgumentNullException.ThrowIfNull(setIds);

        var requested = setIds.ToHashSet(StringComparer.Ordinal);
        if (requested.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("A set id cannot be null, empty, or whitespace.", nameof(setIds));
        }

        if (requested.Count == 0)
        {
            return [];
        }

        var cards = ReadCards(databasePath, new DCLibSqliteSetIdFilter(requested));
        if (cards.Count < requested.Count)
        {
            var found = cards.Select(static card => card.SetId).ToHashSet(StringComparer.Ordinal);
            var missing = requested.Where(id => !found.Contains(id)).Order(StringComparer.Ordinal);
            throw new KeyNotFoundException($"Cards not found in '{databasePath}': {string.Join(", ", missing)}.");
        }

        return cards;
    }

    /// <summary>
    /// Reads a single card from a database opened in read-only mode.
    /// </summary>
    /// <param name="databasePath">The path to the SQLite database file.</param>
    /// <param name="setId">The set id of the card to read.</param>
    /// <returns>The card.</returns>
    /// <exception cref="ArgumentException"><paramref name="databasePath"/> or <paramref name="setId"/> is null, empty, or whitespace.</exception>
    /// <exception cref="KeyNotFoundException">The card is not in the database.</exception>
    /// <exception cref="SqliteException">The database cannot be opened or does not contain the expected schema.</exception>
    /// <exception cref="InvalidDataException">A stored integer is outside the range of its corresponding data type.</exception>
    public static Card ReadOne(string databasePath, string setId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(setId);
        return Read(databasePath, [setId])[0];
    }

    private static List<Card> ReadCards(string databasePath, DCLibSqliteSetIdFilter? filter)
    {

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

        var rows = new List<DCLibSqliteCardRow>();
        using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = DCLibSqliteCardQueries.ReadCards(filter);
            filter?.AddTo(command);

            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                rows.Add(new DCLibSqliteCardRow(
                    reader.GetString(0),
                    (CardTypes)reader.ReadInteger<int>(1),
                    (Colour)reader.ReadInteger<int>(2),
                    (Colour)reader.ReadInteger<int>(3),
                    reader.ReadInteger<int>(4),
                    reader.ReadNullableInteger<short>(5),
                    reader.ReadNullableInteger<short>(6),
                    reader.ReadNullableInteger<int>(7),
                    reader.ReadNullableInteger<int>(8)));
            }
        }

        var cardSetIds = rows.Select(static row => row.SetId).ToHashSet(StringComparer.Ordinal);
        var aliases = DCLibSqliteCardCollectionReader.Read(
            connection,
            transaction,
            cardSetIds,
            DCLibSqliteSchema.DCLibSqliteCardAliases.Table,
            DCLibSqliteSchema.DCLibSqliteCardAliases.AliasId,
            static (reader, ordinal) => reader.ReadInteger<int>(ordinal),
            filter);
        var traits = DCLibSqliteCardCollectionReader.Read(
            connection,
            transaction,
            cardSetIds,
            DCLibSqliteSchema.DCLibSqliteCardTraits.Table,
            DCLibSqliteSchema.DCLibSqliteCardTraits.Trait,
            static (reader, ordinal) => new Trait(reader.ReadInteger<ushort>(ordinal)),
            filter);
        var archetypes = DCLibSqliteCardCollectionReader.Read(
            connection,
            transaction,
            cardSetIds,
            DCLibSqliteSchema.DCLibSqliteCardArchetypes.Table,
            DCLibSqliteSchema.DCLibSqliteCardArchetypes.Archetype,
            static (reader, ordinal) => new Archetype(reader.ReadInteger<ushort>(ordinal)),
            filter);

        var cards = new List<Card>(rows.Count);
        for (var index = 0; index < rows.Count; index++)
        {
            var row = rows[index];
            cards.Add(new Card
            {
                SetId = row.SetId,
                CardType = row.CardType,
                CharacterColour = row.CharacterColour,
                OptionColour = row.OptionColour,
                CardName = row.CardName,
                CardAliases = aliases.TryGetValue(row.SetId, out var cardAliases)
                    ? cardAliases.ToImmutableHashSet()
                    : ImmutableHashSet<int>.Empty,
                // NULL in the database means "no value": keep what Card defaults these properties to.
                PlayCost = row.PlayCost ?? CardDefaults.PlayCost,
                UseCost = row.UseCost ?? CardDefaults.UseCost,
                Dp = row.Dp ?? CardDefaults.Dp,
                Level = row.Level ?? CardDefaults.Level,
                Traits = traits.TryGetValue(row.SetId, out var cardTraits)
                    ? cardTraits
                    : [],
                Archetypes = archetypes.TryGetValue(row.SetId, out var cardArchetypes)
                    ? cardArchetypes
                    : []
            });
        }

        transaction.Commit();
        return cards;
    }

    private static async Task<List<Card>> ReadCardsAsync(
        SqliteConnection connection,
        DCLibSqliteSetIdFilter? filter,
        CancellationToken cancellationToken)
    {
        await using var transaction = connection.BeginTransaction(deferred: true);

        var rows = new List<DCLibSqliteCardRow>();
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = DCLibSqliteCardQueries.ReadCards(filter);
            filter?.AddTo(command);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
            {
                rows.Add(new DCLibSqliteCardRow(
                    reader.GetString(0),
                    (CardTypes)reader.ReadInteger<int>(1),
                    (Colour)reader.ReadInteger<int>(2),
                    (Colour)reader.ReadInteger<int>(3),
                    reader.ReadInteger<int>(4),
                    reader.ReadNullableInteger<short>(5),
                    reader.ReadNullableInteger<short>(6),
                    reader.ReadNullableInteger<int>(7),
                    reader.ReadNullableInteger<int>(8)));
            }
        }

        var cardSetIds = rows.Select(static row => row.SetId).ToHashSet(StringComparer.Ordinal);
        var aliases = await DCLibSqliteCardCollectionReader.ReadAsync(
            connection,
            transaction,
            cardSetIds,
            DCLibSqliteSchema.DCLibSqliteCardAliases.Table,
            DCLibSqliteSchema.DCLibSqliteCardAliases.AliasId,
            static (reader, ordinal) => reader.ReadInteger<int>(ordinal),
            filter,
            cancellationToken).ConfigureAwait(false);
        var traits = await DCLibSqliteCardCollectionReader.ReadAsync(
            connection,
            transaction,
            cardSetIds,
            DCLibSqliteSchema.DCLibSqliteCardTraits.Table,
            DCLibSqliteSchema.DCLibSqliteCardTraits.Trait,
            static (reader, ordinal) => new Trait(reader.ReadInteger<ushort>(ordinal)),
            filter,
            cancellationToken).ConfigureAwait(false);
        var archetypes = await DCLibSqliteCardCollectionReader.ReadAsync(
            connection,
            transaction,
            cardSetIds,
            DCLibSqliteSchema.DCLibSqliteCardArchetypes.Table,
            DCLibSqliteSchema.DCLibSqliteCardArchetypes.Archetype,
            static (reader, ordinal) => new Archetype(reader.ReadInteger<ushort>(ordinal)),
            filter,
            cancellationToken).ConfigureAwait(false);

        var cards = new List<Card>(rows.Count);
        foreach (var row in rows)
        {
            cards.Add(new Card
            {
                SetId = row.SetId,
                CardType = row.CardType,
                CharacterColour = row.CharacterColour,
                OptionColour = row.OptionColour,
                CardName = row.CardName,
                CardAliases = aliases.TryGetValue(row.SetId, out var cardAliases)
                    ? cardAliases.ToImmutableHashSet()
                    : ImmutableHashSet<int>.Empty,
                // NULL in the database means "no value": keep what Card defaults these properties to.
                PlayCost = row.PlayCost ?? CardDefaults.PlayCost,
                UseCost = row.UseCost ?? CardDefaults.UseCost,
                Dp = row.Dp ?? CardDefaults.Dp,
                Level = row.Level ?? CardDefaults.Level,
                Traits = traits.TryGetValue(row.SetId, out var cardTraits)
                    ? cardTraits
                    : [],
                Archetypes = archetypes.TryGetValue(row.SetId, out var cardArchetypes)
                    ? cardArchetypes
                    : []
            });
        }

        await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
        return cards;
    }
}
