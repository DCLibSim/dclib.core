namespace DCLib.Core.Game;

using DCLib.Core.Data;
using DCLib.Core.Data.Types;
using DCLib.Core.Extensions;
using DCLib.Core.Game.Models;
using DCLib.Core.Services.AbilityService;
using NLua;

internal sealed class GameCard
{
    private readonly IAbilityService abilityService;

    /// <summary>
    /// Initialises a card that belongs to the game.
    /// </summary>
    /// <param name="card"></param>
    /// <param name="player"></param>
    /// <param name="abilityService"></param>
    public GameCard(Card card, Player player, IAbilityService abilityService)
    {
        this.abilityService = abilityService;
        this.CardData = card;
        this.Owner = player;
        this.Controller = player;
    }

    /// <summary>
    /// The unique identifier for the card as part of the game.
    /// </summary>
    public GameCardId FieldId { get; init; } = new();

    /// <summary>
    /// The original data for the card.
    /// </summary>
    public required Card CardData { get; init; }

    /// <summary>
    /// The player that this card belongs to at the start of the game.
    /// </summary>
    public required Player Owner { get; init; }

    /// <summary>
    /// The player that this card currently belongs to on the field.
    /// </summary>
    public required Player Controller { get;  set; }

    /// <summary>
    /// The zone that the card is located in. The card should start in the deck.
    /// </summary>
    /// <remarks>
    /// A card can only be in one location, but may be revealed as well.
    /// </remarks>
    public Location CardLocation { get; internal set; }

    /// <summary>
    /// If the card is face-up in the zone without being revealed.
    /// </summary>
    public bool IsFaceup { get; init; }

    /// <summary>
    /// If the card is turned horizontally.
    /// </summary>
    public bool IsSuspended { get; init; }

    /// <summary>
    /// Creates an ability coming from this card, that can be applied to
    /// the same card or another card as the handler.
    /// </summary>
    /// <returns>A new instance of an <see cref="Ability"/> object.</returns>
    public Ability CreateAbility()
    {
        return new Ability
        {
            Source = this
        };
    }

    /// <summary>
    /// Used to add a new ability to the card, and sets the handler of the ability.
    /// </summary>
    /// <param name="ability">The ability to add ot this card.</param>
    public void AddAbility(Ability ability)
    {
        // Abilities.Add(ability);
        ability.Handler = this;
    }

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
    /// Determines if the current card belongs to any of the locations provided.
    /// </summary>
    /// <param name="location">All locations that are to be checked.</param>
    /// <returns>If the card belongs to any of the locations provided.</returns>
    public bool IsLocation(Location location)
    {
        // A card cannot be in multiple locations at once.
        // However, it can be in a location and revealed at the same time.
        // Revealed cards are generally not considered in the same location as the
        // original location. So we don't want revealed cards to match the location.
        return (location & this.CardLocation) == this.CardLocation;
    }

    /// <summary>
    /// Determines whether card has the designated colour.
    /// </summary>
    /// <param name="colours">A flag of all the different colours.</param>
    /// <returns>If the card belongs to the colour.</returns>
    public bool IsColour(Colour colours)
    {
        return (this.CardData.Colour & colours) > 0;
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
    /// Determines whether the card has a trait.
    /// </summary>
    /// <param name="traitArchetypes">A list of traits that will be accepted.</param>
    /// <returns>If the card belongs to any of the provided traits.</returns>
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

    internal static void RegisterFunctions(Lua lua)
    {
        lua.RegisterFunction<GameCard>(nameof(CreateAbility));
        lua.RegisterFunction<GameCard>(nameof(IsArchetype));
        lua.RegisterFunction<GameCard>(nameof(IsColour));
        lua.RegisterFunction<GameCard>(nameof(IsTrait));
        lua.RegisterFunction<GameCard>(nameof(IsTraitArchetype));
    }
}
