namespace DCLib.Core.Data.Sqlite.Reading;

using Types;

/// <summary>
/// One row of the <c>Cards</c> table, before the card's aliases, traits and archetypes from the other tables are added.
/// </summary>
internal sealed record DcLibSqliteCardRow(
    string SetId,
    CardTypes CardType,
    Colour CharacterColour,
    Colour OptionColour,
    int CardName,
    short? PlayCost,
    short? UseCost,
    int? Dp,
    int? Level);
