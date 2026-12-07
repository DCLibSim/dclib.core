namespace DCLib.Core.Data.Sqlite.Schema;

/// <summary>
/// What kind of trait a trait is, as stored in the <c>Category</c> column of the <c>CardTraits</c> table.
/// </summary>
/// <remarks>
/// The category is independent of where a card stores the trait. For example, <c>Unknown</c> is an
/// <see cref="Attribute"/> even when it appears in a card's Type collection. The database classification is authoritative,
/// so nothing should infer a category from a trait's numeric value. The rules engine and the Lua interpreter do not read it.
/// </remarks>
public enum TraitCategory : byte
{
    /// <summary>
    /// A form trait.
    /// </summary>
    Form = 0,

    /// <summary>
    /// An attribute trait.
    /// </summary>
    Attribute = 1,

    /// <summary>
    /// A type trait.
    /// </summary>
    Type = 2
}
