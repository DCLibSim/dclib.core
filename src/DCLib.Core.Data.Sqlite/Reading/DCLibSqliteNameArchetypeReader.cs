namespace DCLib.Core.Data.Sqlite.Reading;

using Microsoft.Data.Sqlite;
using Schema;
using Types;

/// <summary>
/// Reads the <c>NameArchetypes</c> table. An archetype belongs to a card name, not to a card, so a card has every archetype of its own
/// name and of each of its alias names. The table is small (one row per name and archetype), so it is read whole rather than filtered by card.
/// </summary>
internal static class DcLibSqliteNameArchetypeReader
{
    private static readonly string Query =
        $"SELECT {DcLibSqliteSchema.DcLibSqliteNameArchetypes.CardName}, {DcLibSqliteSchema.DcLibSqliteNameArchetypes.Archetype} " +
        $"FROM {DcLibSqliteSchema.DcLibSqliteNameArchetypes.Table};";

    /// <summary>
    /// Reads every row of <c>NameArchetypes</c>.
    /// </summary>
    /// <param name="connection">The open connection.</param>
    /// <param name="transaction">The transaction the read belongs to.</param>
    /// <returns>The archetypes of each name id. Names without an archetype have no entry.</returns>
    /// <exception cref="InvalidDataException">A stored integer does not fit its data type.</exception>
    public static Dictionary<int, HashSet<Archetype>> Read(SqliteConnection connection, SqliteTransaction transaction)
    {
        var archetypesByName = new Dictionary<int, HashSet<Archetype>>();
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = Query;

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            Add(archetypesByName, reader.ReadInteger<int>(0), new Archetype(reader.ReadInteger<ushort>(1)));
        }

        return archetypesByName;
    }

    /// <summary>
    /// Asynchronously reads every row of <c>NameArchetypes</c>.
    /// </summary>
    /// <param name="connection">The open connection.</param>
    /// <param name="transaction">The transaction the read belongs to.</param>
    /// <param name="cancellationToken">A token that can cancel the read.</param>
    /// <returns>The archetypes of each name id. Names without an archetype have no entry.</returns>
    /// <exception cref="InvalidDataException">A stored integer does not fit its data type.</exception>
    public static async Task<Dictionary<int, HashSet<Archetype>>> ReadAsync(
        SqliteConnection connection,
        SqliteTransaction transaction,
        CancellationToken cancellationToken)
    {
        var archetypesByName = new Dictionary<int, HashSet<Archetype>>();
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = Query;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            Add(archetypesByName, reader.ReadInteger<int>(0), new Archetype(reader.ReadInteger<ushort>(1)));
        }

        return archetypesByName;
    }

    /// <summary>
    /// The archetypes of a card: those of its own name plus those of each alias name.
    /// </summary>
    /// <param name="cardName">The card's name id.</param>
    /// <param name="aliasIds">The card's alias name ids, or null if it has none.</param>
    /// <param name="archetypesByName">The archetypes of each name id, from <see cref="Read"/>.</param>
    /// <returns>A new set, empty when none of the card's names has an archetype.</returns>
    public static HashSet<Archetype> ForCard(
        int cardName,
        IEnumerable<int>? aliasIds,
        IReadOnlyDictionary<int, HashSet<Archetype>> archetypesByName)
    {
        var archetypes = new HashSet<Archetype>();
        if (archetypesByName.TryGetValue(cardName, out var ofName))
        {
            archetypes.UnionWith(ofName);
        }

        if (aliasIds is not null)
        {
            foreach (var aliasId in aliasIds)
            {
                if (archetypesByName.TryGetValue(aliasId, out var ofAlias))
                {
                    archetypes.UnionWith(ofAlias);
                }
            }
        }

        return archetypes;
    }

    private static void Add(Dictionary<int, HashSet<Archetype>> archetypesByName, int cardName, Archetype archetype)
    {
        if (!archetypesByName.TryGetValue(cardName, out var archetypes))
        {
            archetypes = [];
            archetypesByName.Add(cardName, archetypes);
        }

        archetypes.Add(archetype);
    }
}
