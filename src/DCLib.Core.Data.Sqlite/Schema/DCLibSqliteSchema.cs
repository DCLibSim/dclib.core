namespace DCLib.Core.Data.Sqlite.Schema;

/// <summary>
/// The table and column names of the card database. <c>Schema.sql</c> is the definition of the database;
/// this class is the only place in code that repeats its names, so the reader (and a future writer) cannot drift apart.
/// </summary>
internal static class DCLibSqliteSchema
{
    /// <summary>
    /// The column that links every table back to <see cref="DCLibSqliteCards"/>.
    /// </summary>
    public const string SetId = "SetId";

    /// <summary>
    /// The <c>Cards</c> table: one row per card.
    /// </summary>
    public static class DCLibSqliteCards
    {
        public const string Table = "Cards";
        public const string CardType = "CardType";
        public const string CharacterColour = "CharacterColour";
        public const string OptionColour = "OptionColour";
        public const string CardName = "CardName";
        public const string PlayCost = "PlayCost";
        public const string UseCost = "UseCost";
        public const string Dp = "Dp";
        public const string Level = "Level";
    }

    /// <summary>
    /// The <c>CardAliases</c> table: the other card name ids of a card.
    /// </summary>
    public static class DCLibSqliteCardAliases
    {
        public const string Table = "CardAliases";
        public const string AliasId = "AliasId";
    }

    /// <summary>
    /// The <c>CardTraits</c> table: the traits of a card.
    /// </summary>
    public static class DCLibSqliteCardTraits
    {
        public const string Table = "CardTraits";
        public const string Trait = "Trait";
    }

    /// <summary>
    /// The <c>CardArchetypes</c> table: the archetypes of a card.
    /// </summary>
    public static class DCLibSqliteCardArchetypes
    {
        public const string Table = "CardArchetypes";
        public const string Archetype = "Archetype";
    }
}
