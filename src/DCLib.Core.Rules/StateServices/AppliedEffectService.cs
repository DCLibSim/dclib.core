namespace DCLib.Core.Rules.StateServices;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.FieldQueryUtilities;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;

/// <summary>
/// Provides services for managing the lifecycle and application of continuous abilities.
/// Tracks which continuous abilities are active, queries applied effects on game entities,
/// and updates the active ability state when game state changes occur.
/// </summary>
internal interface IAppliedEffectService
{
    /// <summary>
    /// Gets all currently active continuous abilities.
    /// </summary>
    /// <returns>A set of abilities that were set up as active during the last continuous check.</returns>
    public IEnumerable<AbilityId> GetActiveContinuousAbilities();

    /// <summary>
    /// Gets all continuous abilities applying a specific effect to the specified card.
    /// </summary>
    /// <param name="cardId">The card to query applied effects for.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>An enumeration of ability identifiers that apply the specified effect to the card (ordered oldest to newest).</returns>
    public IEnumerable<AbilityId> GetAppliedEffectsForCard(GameCardId cardId, AppliedEffect appliedEffect);

    /// <summary>
    /// Gets all continuous abilities applying a specific effect to the specified character.
    /// </summary>
    /// <param name="characterId">The character to query applied effects for.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>An enumeration of ability identifiers that apply the specified effect to the character (ordered oldest to newest).</returns>
    public IEnumerable<AbilityId> GetAppliedEffectsForCharacter(GameCharacterId characterId, AppliedEffect appliedEffect);

    /// <summary>
    /// Gets all continuous abilities applying a specific effect to the specified player.
    /// </summary>
    /// <param name="player">The player to query applied effects for.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>An enumeration of ability identifiers that apply the specified effect to the player (ordered oldest to newest).</returns>
    public IEnumerable<AbilityId> GetAppliedEffectsForPlayer(Player player, AppliedEffect appliedEffect);

    /// <summary>
    /// Gets the most recently applied continuous ability of a specific effect type on the specified card.
    /// </summary>
    /// <param name="cardId">The card to query.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>The ability identifier of the most recent ability applying the specified effect, or null if none are active.</returns>
    public AbilityId? GetLastAppliedEffectsForCard(GameCardId cardId, AppliedEffect appliedEffect);

    /// <summary>
    /// Gets the most recently applied continuous ability of a specific effect type on the specified character.
    /// </summary>
    /// <param name="characterId">The character to query.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>The ability identifier of the most recent ability applying the specified effect, or null if none are active.</returns>
    public AbilityId? GetLastAppliedEffectsForCharacter(GameCharacterId characterId, AppliedEffect appliedEffect);

    /// <summary>
    /// Gets the most recently applied continuous ability of a specific effect type affecting the specified player.
    /// </summary>
    /// <param name="player">The player to query.</param>
    /// <param name="appliedEffect">The type of applied effect to filter on.</param>
    /// <returns>The ability identifier of the most recent ability applying the specified effect, or null if none are active.</returns>
    public AbilityId? GetLastAppliedEffectsForPlayer(Player player, AppliedEffect appliedEffect);
    
    /// <summary>
    /// Checks if a continuous ability is currently active as part of the card.
    /// </summary>
    /// <param name="ability">The registered continuous ability to check.</param>
    /// <param name="eventProperties">The properties of the most recent event.</param>
    /// <returns>If the registered continuous ability is active.</returns>
    public bool IsActive(RegisteredAbility ability, EventProperties? eventProperties = null);
    
    /// <summary>
    /// Updates all information related to continuous abilities, regarding which ones are active and which cards, characters or players they apply to.
    /// </summary>
    /// <param name="eventProperties">The properties of the most recent event.</param>
    public void UpdateAppliedEffects(EventProperties? eventProperties = null);
}

internal sealed class AppliedEffectService : IAppliedEffectService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IQueryAbilityService service;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameCharacterRepository gameCharacterRepository;
    private readonly IGameStateService gameStateService;

    /// <summary>
    /// A list of registered abilities that were found to be active in the last check, used to compare which abilities are newer.
    /// </summary>
    private readonly HashSet<RegisteredAbility> previouslyActiveAbilities = [];
    
    // All of the dictionaries for storing data regarding which continuous abilities are applying to which cards, characters, and players.
    // The abilities are ordered from oldest to newest, meaning that the newest abilities should take priority in cases where order matters.
    private readonly Dictionary<GameCardId, HashSet<AbilityId>> appliedEffectsToCards = new();
    private readonly Dictionary<GameCharacterId, HashSet<AbilityId>> appliedEffectsToCharacters = new();
    private readonly Dictionary<Player, HashSet<AbilityId>> appliedEffectsToPlayers = new();

    public AppliedEffectService(
        IAbilityRepository abilityRepository,
        IQueryAbilityService service,
        IGameFieldRepository gameFieldRepository,
        IGameCharacterRepository gameCharacterRepository,
        IGameStateService gameStateService)
    {
        this.abilityRepository = abilityRepository;
        this.service = service;
        this.gameFieldRepository = gameFieldRepository;
        this.gameCharacterRepository = gameCharacterRepository;
        this.gameStateService = gameStateService;
    }

    public IEnumerable<AbilityId> GetActiveContinuousAbilities()
    {
        return previouslyActiveAbilities
            .Select(a => a.AbilityIdentifier) ;
    }
    
    public IEnumerable<AbilityId> GetAppliedEffectsForCard(GameCardId cardId, AppliedEffect appliedEffect)
    {
        return appliedEffectsToCards.TryGetValue(cardId, out var effects)
            ? effects.Where(abilityId => abilityRepository.GetAbilityById(abilityId)?.Effect == appliedEffect)
            : [];
    }
    
    public IEnumerable<AbilityId> GetAppliedEffectsForCharacter(GameCharacterId characterId, AppliedEffect appliedEffect)
    {
        return appliedEffectsToCharacters.TryGetValue(characterId, out var effects)
            ? effects.Where(abilityId => abilityRepository.GetAbilityById(abilityId)?.Effect == appliedEffect)
            : [];
    }
    
    public IEnumerable<AbilityId> GetAppliedEffectsForPlayer(Player player, AppliedEffect appliedEffect)
    {
        return appliedEffectsToPlayers.TryGetValue(player, out var effects)
            ? effects.Where(abilityId => abilityRepository.GetAbilityById(abilityId)?.Effect == appliedEffect)
            : [];
    }
    
    public AbilityId? GetLastAppliedEffectsForCard(GameCardId cardId, AppliedEffect appliedEffect)
    {
        return appliedEffectsToCards.TryGetValue(cardId, out var effects)
            ? effects.Last(abilityId => abilityRepository.GetAbilityById(abilityId)?.Effect == appliedEffect)
            : null;
    }
    
    public AbilityId? GetLastAppliedEffectsForCharacter(GameCharacterId characterId, AppliedEffect appliedEffect)
    {
        return appliedEffectsToCharacters.TryGetValue(characterId, out var effects)
            ? effects.Last(abilityId => abilityRepository.GetAbilityById(abilityId)?.Effect == appliedEffect)
            : null;
    }
    
    public AbilityId? GetLastAppliedEffectsForPlayer(Player player, AppliedEffect appliedEffect)
    {
        return appliedEffectsToPlayers.TryGetValue(player, out var effects)
            ? effects.Last(abilityId => abilityRepository.GetAbilityById(abilityId)?.Effect == appliedEffect)
            : null;
    }
    
    public bool IsActive(RegisteredAbility ability, EventProperties? eventProperties = null)
    {
        return ability.AbilityType is AbilityType.Continuous && service.IsHandlerInLocation(ability) && service.IsSatisfyCondition(ability, eventProperties);
    }

    public void UpdateAppliedEffects(EventProperties? eventProperties = null)
    {
        var activeContinuousAbilities = GetActiveRegisteredAbilities(eventProperties).ToHashSet();
        previouslyActiveAbilities.RemoveWhere(aId => activeContinuousAbilities.All(a => a != aId));
        activeContinuousAbilities.RemoveWhere(previouslyActiveAbilities.Contains);
        
        foreach (var ability in activeContinuousAbilities)
        {
            previouslyActiveAbilities.Add(ability);
        }

        foreach (var ability in previouslyActiveAbilities)
        {
            // If the ability does not have a field effect, then it will only ever apply to itself.
            if (!ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Field))
            {
                service.GetHandler(ability).Match(
                    card => AddAppliedEffectToCard(ability.AbilityIdentifier, card),
                    character => AddAppliedEffectToCharacter(ability.AbilityIdentifier, character),
                    player => AddAppliedEffectToPlayer(ability.AbilityIdentifier, player));
            }
            
            var abilityHandlerPlayer = service.GetHandlerPlayer(ability);
            if (ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Player))
            {
                // If the ability affects a player, we check that the target location is not 0 (which would indicate it doesn't target said player at all),
                // and if so we add the effect to the appropriate player(s) based on the target location flags.
                if (ability.TargetLocation.Owner > Location.Unknown)
                {
                    AddAppliedEffectToPlayer(ability.AbilityIdentifier, abilityHandlerPlayer);
                }
                
                if (ability.TargetLocation.Opponent > Location.Unknown)
                {
                    AddAppliedEffectToPlayer(ability.AbilityIdentifier, Player.InvertPlayer(abilityHandlerPlayer));
                }
            }
            
            // If the ability does not affect a player, get all matching cards and characters to its targeting condition.
            // Then add the effect to all of those cards or characters.
            var matchingCards = gameStateService.GetMatchingCards(
                (id, p) => ability.Target(ability.AbilityIdentifier, id, null, null, null),
                abilityHandlerPlayer,
                ability.TargetLocation.Owner,
                ability.TargetLocation.Opponent,
                null,
                []) ;
            _ = matchingCards.Select(cardId => AddAppliedEffectToCard(ability.AbilityIdentifier, cardId));

            var matchingCharacters = gameStateService.GetMatchingCharacters(
                (id, p) => ability.Target(ability.AbilityIdentifier, null, id, null, null),
                abilityHandlerPlayer,
                ability.TargetLocation.Owner,
                ability.TargetLocation.Opponent,
                null,
                []);
            _ = matchingCharacters.Select(characterId => AddAppliedEffectToCharacter(ability.AbilityIdentifier, characterId));
        }
    }
    
    private bool AddAppliedEffectToCard(AbilityId abilityId, GameCardId cardId)
    {
        if (appliedEffectsToCards.TryGetValue(cardId, out var appliedEffects))
        {
            return appliedEffects.Add(abilityId);
        }

        appliedEffects = new HashSet<AbilityId>();
        appliedEffectsToCards[cardId] = appliedEffects;

        return appliedEffects.Add(abilityId);
    }

    private bool AddAppliedEffectToCharacter(AbilityId abilityId, GameCharacterId cardId)
    {
        if (appliedEffectsToCharacters.TryGetValue(cardId, out var appliedEffects))
        {
            return appliedEffects.Add(abilityId);
        }

        appliedEffects = new HashSet<AbilityId>();
        appliedEffectsToCharacters[cardId] = appliedEffects;

        return appliedEffects.Add(abilityId);
    }

    private bool AddAppliedEffectToPlayer(AbilityId abilityId, Player player)
    {
        if (appliedEffectsToPlayers.TryGetValue(player, out var appliedEffects))
        {
            return appliedEffects.Add(abilityId);
        }

        appliedEffects = new HashSet<AbilityId>();
        appliedEffectsToPlayers[player] = appliedEffects;

        return appliedEffects.Add(abilityId);
    }

    private IList<RegisteredAbility> GetActiveRegisteredAbilities(EventProperties? eventProperties = null)
    {
        return abilityRepository.GetContinuousAbilities()
            .Where(ability => IsActive(ability, eventProperties))
            .ToList();
    }
}