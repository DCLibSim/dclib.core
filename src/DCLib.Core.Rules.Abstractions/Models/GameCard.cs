namespace DCLib.Core.Rules.Abstractions.Models;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using Types;

/// <summary>
/// Represents a game card instance with ownership and data, used to track cards in play and their states.
/// </summary>
public sealed class GameCard
{
    /// <summary>
    /// Initialises a card that belongs to the game.
    /// </summary>
    /// <param name="card"></param>
    /// <param name="player"></param>
    public GameCard(Card card, Player player)
    {
        this.CardData = card;
        this.Owner = player;
    }

    /// <summary>
    /// The unique identifier for the card as part of the game.
    /// </summary>
    public GameCardId GlobalId { get; init; } = new();

    /// <summary>
    /// The unique identifier to associate the card as part of a zone.
    /// </summary>
    public CardFieldId FieldId { get; set; } = new();

    /// <summary>
    /// The original data for the card.
    /// </summary>
    public Card CardData { get; init; }

    /// <summary>
    /// The player that this card belongs to at the start of the game.
    /// </summary>
    public Player Owner { get; init; }

    /// <summary>
    /// If the card is face-up in the zone without being revealed.
    /// Face-up is not the same state as revealed. Change it through <c>IGameCardRepository.SetFaceUp</c> only.
    /// </summary>
    public bool IsFaceup { get; set; }

    /// <summary>
    /// Determines whether the card belongs to any of the requested archetypes.
    /// </summary>
    /// <param name="archetypes">A list of archetypes that we are concerned about.</param>
    /// <returns>If the card belongs to 1 of the provided archetypes.</returns>
    public bool IsArchetype(params Archetype[] archetypes)
    {
        foreach (var archetype in this.CardData.Archetypes)
        {
            foreach (var checkArchetype in archetypes)
            {
                if (archetype.IsArchetype(checkArchetype))
                {
                    return true;
                }
            }
        }
        
        return false;
    }

    /// <summary>
    /// Determines whether card has the designated colour.
    /// </summary>
    /// <param name="colours">A flag of all the different colours.</param>
    /// <returns>If the card belongs to the colour.</returns>
    public bool IsColour(Colour colours)
    {
        return (this.CardData.CharacterColour & colours) > 0;
    }

    /// <summary>
    /// Determines if the card's name exactly matches the value.
    /// It will also check its aliases.
    /// </summary>
    /// <returns>If the card matches the card name or its aliases matches the card name.</returns>
    public bool IsCardName(int cardName)
    {
        if (this.CardData.CardName == cardName)
        {
            return true;
        }

        return this.CardData.CardAliases.Contains(cardName);
    }

    /// <summary>
    /// Determines whether the card has a trait.
    /// </summary>
    /// <param name="traits">A list of traits that will be accepted.</param>
    /// <returns>If the card belongs to any of the provided traits.</returns>
    public bool IsTrait(params Trait[] traits)
    {
        foreach (var trait in traits)
        {
            if (this.CardData.Traits.Contains(trait))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Determines whether one of the card's traits belongs to a trait archetype (see <see cref="TraitArchetype"/>).
    /// </summary>
    /// <param name="traitArchetypes">The trait archetypes that will be accepted. A check that names several archetypes at once needs a single trait in all of them.</param>
    /// <returns>If any one of the card's traits is in any of the provided trait archetype checks.</returns>
    public bool IsTraitArchetype(params TraitArchetype[] traitArchetypes)
    {
        foreach (var archetype in this.CardData.Traits)
        {
            foreach (var checkArchetype in traitArchetypes)
            {
                if (archetype.IsArchetype(checkArchetype))
                {
                    return true;
                }
            }
        }

        return false;
    }
}
