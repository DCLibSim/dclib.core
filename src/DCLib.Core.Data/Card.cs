namespace DCLib.Core.Data;

using System.Collections.Immutable;
using DCLib.Core.Data.Types;
using IdEncoder;

/// <summary>
/// Represents a card's data and information.
/// </summary>
public sealed class Card
{
    /// <summary>
    /// The Set Number of the card, and identifier for the card's data.
    /// </summary>
    public required string SetId { get; init; }

    /// <summary>
    /// For the purposes of tracking card group once per turn restrictions,
    /// custom trigger events, and custom applied effects. We should make sure
    /// that a set identifier's id is usable as an integer. 
    /// </summary>
    public int SetIdInteger => CardIdEncoder.GetLuaId(SetId);

    /// <summary>
    /// The type of the card, some cards can have multiple card types
    /// during a game.
    /// </summary>
    public required CardTypes CardType { get; init; } = 0;

    /// <summary>
    /// The colours associated with the card as a Digimon or Tamer, a card can have multiple colours.
    /// </summary>
    /// <remarks>
    /// Currently, there are no gameplay benefits to the sequence of a card's
    /// colours, so a flag is used instead.
    /// </remarks>
    public Colour CharacterColour { get; init; } = 0;
    
    /// <summary>
    /// The colours associated with the card's option-side, specific to options and dual cards.
    /// </summary>
    public Colour OptionColour { get; init; } = 0;

    /// <summary>
    /// The card name Id assigned to the card.
    /// The text can change based on the client's language translation.
    /// However, all game interactions should remain the same.
    /// </summary>
    public required int CardName { get; init; }

    /// <summary>
    /// Other card names assigned to the card.
    /// The text can change based on the client's language translation.
    /// However, all game interactions should remain the same.
    /// </summary>
    public ImmutableHashSet<int> CardAliases { get; init; } = [];

    /// <summary>
    /// The play cost of a Digimon or Tamer card.
    /// </summary>
    public short PlayCost { get; init; } = -1;

    /// <summary>
    /// The use cost of an Option card.
    /// </summary>
    public short UseCost { get; init; } = -1;

    /// <summary>
    /// The Digimon's Power.
    /// </summary>
    public int Dp { get; init; } = -1;

    /// <summary>
    /// The level of the Digimon.
    /// </summary>
    public int Level { get; init; } = -1;

    /// <summary>
    /// A set of the card's traits (Form, Attribute, and Type)
    /// used for classification of certain cards.
    /// </summary>
    public HashSet<Trait> Traits { get; init; } = [];

    /// <summary>
    /// A list of all archetypes the card belongs to.
    /// Archetypes are defined as unsigned integers with their own
    /// unique comparison.
    /// </summary>
    public HashSet<Archetype> Archetypes { get; init; } = [];
}
