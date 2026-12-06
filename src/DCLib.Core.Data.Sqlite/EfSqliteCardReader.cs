namespace DCLib.Core.Data.Sqlite;

using System.Collections.Immutable;
using DCLib.Core.Data.Types;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

/// <summary>
/// Reads card data through the EF Core SQLite model.
/// </summary>
public static class EfSqliteCardReader
{
    /// <summary>
    /// Reads all cards from a database opened in read-only mode.
    /// </summary>
    /// <param name="databasePath">The path to the SQLite database file.</param>
    /// <returns>The cards stored in the database.</returns>
    /// <exception cref="ArgumentException"><paramref name="databasePath"/> is null, empty, or whitespace.</exception>
    /// <exception cref="SqliteException">The database cannot be opened or does not contain the expected schema.</exception>
    /// <exception cref="InvalidDataException">A stored trait or archetype is outside the supported range.</exception>
    public static IReadOnlyList<Card> ReadAll(string databasePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(databasePath);

        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            Mode = SqliteOpenMode.ReadOnly
        }.ToString();
        var options = new DbContextOptionsBuilder<SqliteCardDbContext>()
            .UseSqlite(connectionString)
            .Options;

        using var context = new SqliteCardDbContext(options);
        var entities = context.Cards
            .AsNoTracking()
            .AsSplitQuery()
            .Include(card => card.Aliases)
            .Include(card => card.Traits)
            .Include(card => card.Archetypes)
            .OrderBy(card => card.SetId)
            .ToArray();

        return entities.Select(ToCard).ToArray();
    }

    private static Card ToCard(CardEntity entity)
    {
        return new Card
        {
            SetId = entity.SetId,
            CardType = (CardTypes)entity.CardType,
            DigimonColour = (Colour)entity.DigimonColour,
            OptionColour = (Colour)entity.OptionColour,
            CardName = entity.CardName,
            CardAliases = entity.Aliases.Select(alias => alias.AliasId).ToImmutableHashSet(),
            PlayCost = entity.PlayCost,
            UseCost = entity.UseCost,
            Dp = entity.Dp,
            Level = entity.Level,
            Traits = entity.Traits.Select(trait => new Trait(ReadUInt16(trait.Trait, "Trait"))).ToHashSet(),
            Archetypes = entity.Archetypes
                .Select(archetype => new Archetype(ReadUInt16(archetype.Archetype, "Archetype")))
                .ToHashSet()
        };
    }

    private static ushort ReadUInt16(int value, string columnName)
    {
        if (value is < ushort.MinValue or > ushort.MaxValue)
        {
            throw new InvalidDataException(
                $"SQLite value '{value}' in column '{columnName}' is outside the UInt16 range.");
        }

        return (ushort)value;
    }
}
