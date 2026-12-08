namespace DCLib.Core.Data.Sqlite.Schema;

/// <summary>
/// The table and column names of the card database. <c>Schema.sql</c> is the definition of the database;
/// this class is the only place in code that repeats its names, so the reader (and a future writer) cannot drift apart.
/// </summary>
internal static class DcLibSqliteSchema
{
    /// <summary>
    /// The column that links every table back to <see cref="DcLibSqliteCards"/>.
    /// </summary>
    public const string SetId = "SetId";

    /// <summary>
    /// The <c>Cards</c> table: one row per card.
    /// </summary>
    public static class DcLibSqliteCards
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
        public const string Format = "Format";
    }

    /// <summary>
    /// The <c>CardAliases</c> table: the other card name ids of a card.
    /// </summary>
    public static class DcLibSqliteCardAliases
    {
        public const string Table = "CardAliases";
        public const string AliasId = "AliasId";
    }

    /// <summary>
    /// The <c>CardTraits</c> table: the traits of a card.
    /// </summary>
    public static class DcLibSqliteCardTraits
    {
        public const string Table = "CardTraits";
        public const string Trait = "Trait";
        public const string Category = "Category";
    }

    /// <summary>
    /// The <c>NameArchetypes</c> table: the archetypes of a card name. A card has the archetypes of its name and of its aliases.
    /// </summary>
    public static class DcLibSqliteNameArchetypes
    {
        public const string Table = "NameArchetypes";
        public const string CardName = "CardName";
        public const string Archetype = "Archetype";
    }

    /// <summary>
    /// The <c>CardArtwork</c> table: one row per printing of a card artwork (image, block and set).
    /// </summary>
    public static class DcLibSqliteCardArtwork
    {
        public const string Table = "CardArtwork";
        public const string CardArtworkId = "CardArtworkId";
        public const string ImageKey = "ImageKey";
        public const string Block = "Block";
        public const string SetNumber = "SetNumber";
        public const string IsPrimary = "IsPrimary";
    }
}
