namespace DCLib.Core.Rules.AbilityStateServices.AppliedEffect.Models;

using System.Collections;
using System.Collections.Generic;
using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// Tracks the state of applied effects and granted abilities.
/// This class ONLY stores state - no business logic decisions are made here.
/// </summary>
internal sealed class AppliedEffectTracker
{
    /// <summary>
    /// A list of registered persistent abilities that were already active, and which version number they were activated in.
    /// </summary>
    private readonly Dictionary<AbilityId, int> activatedPersistentAbilities = new();
    
    /// <summary>
    /// A dictionary of effects being applied to individual cards.
    /// </summary>
    private readonly Dictionary<GameCardId, HashSet<AbilityId>> appliedEffectsToCards = new();
    
    /// <summary>
    /// A dictionary of effects being applied to a character.
    /// </summary>
    private readonly Dictionary<GameCharacterId, HashSet<AbilityId>> appliedEffectsToCharacters = new();
    
    /// <summary>
    /// A dictionary of effects being applied to players.
    /// </summary>
    private readonly Dictionary<Player, HashSet<AbilityId>> appliedEffectsToPlayers = new();

    /// <summary>
    /// Adds an ability as persistent.
    /// </summary>
    /// <param name="abilityId">The ability to register as persistent.</param>
    /// <param name="gameStateVersion">The game state version that it was registered at.</param>
    public void AddAbilityAsPersistent(AbilityId abilityId, int gameStateVersion)
    {
        // If there is already a value, we should always use the earlier one.
        activatedPersistentAbilities.TryAdd(abilityId, gameStateVersion);
    }
    
    /// <summary>
    /// Adds an ability as applying to a card.
    /// </summary>
    /// <param name="abilityId">The ability that is to be applying to the card.</param>
    /// <param name="cardId">The card the ability is applying to.</param>
    /// <returns>If it was added, or was already there.</returns>
    public bool AddAppliedEffectToCard(AbilityId abilityId, GameCardId cardId)
    {
        if (appliedEffectsToCards.TryGetValue(cardId, out var appliedEffects))
        {
            return appliedEffects.Add(abilityId);
        }

        appliedEffects = new HashSet<AbilityId>();
        appliedEffectsToCards[cardId] = appliedEffects;

        return appliedEffects.Add(abilityId);
    }

    /// <summary>
    /// Adds an ability as applying to a character.
    /// </summary>
    /// <param name="abilityId">The ability that is to be applying to the character.</param>
    /// <param name="characterId">The character the ability is applying to.</param>
    /// <returns>If it was added, or was already there.</returns>
    public bool AddAppliedEffectToCharacter(AbilityId abilityId, GameCharacterId characterId)
    {
        if (appliedEffectsToCharacters.TryGetValue(characterId, out var appliedEffects))
        {
            return appliedEffects.Add(abilityId);
        }

        appliedEffects = new HashSet<AbilityId>();
        appliedEffectsToCharacters[characterId] = appliedEffects;

        return appliedEffects.Add(abilityId);
    }

    /// <summary>
    /// Adds an ability as applying to a player.
    /// </summary>
    /// <param name="abilityId">The ability that is to be applying to the player.</param>
    /// <param name="player">The player the ability is applying to.</param>
    /// <returns>If it was added, or was already there.</returns>
    public bool AddAppliedEffectToPlayer(AbilityId abilityId, Player player)
    {
        if (appliedEffectsToPlayers.TryGetValue(player, out var appliedEffects))
        {
            return appliedEffects.Add(abilityId);
        }

        appliedEffects = new HashSet<AbilityId>();
        appliedEffectsToPlayers[player] = appliedEffects;

        return appliedEffects.Add(abilityId);
    }
    
    /// <summary>
    /// Compares the order of which persistent abilities became active. 
    /// </summary>
    /// <param name="x">The first ability.</param>
    /// <param name="y">The second ability.</param>
    /// <returns>A comparison integer.</returns>
    public int ComparePersistencePriority(AbilityId x, AbilityId y)
    {
        // If the ability is not a persistent ability or was never active, set it to -1. Making sure the other takes priority.
        var xActivatedTime = activatedPersistentAbilities.GetValueOrDefault(x, -1);
        var yActivatedTime = activatedPersistentAbilities.GetValueOrDefault(y, -1);

        // If they are equal, do a comparison between which got activated first.
        return xActivatedTime.CompareTo(yActivatedTime);
    }
    
    /// <summary>
    /// Gets all the cards that have an applied effect.
    /// </summary>
    /// <returns>A list of all cards that have an applied effect.</returns>
    public IEnumerable<GameCardId> GetAllCardsWithAppliedEffects()
    {
        return appliedEffectsToCards.Keys;
    }

    /// <summary>
    /// Gets all the characters that have an applied effect.
    /// </summary>
    /// <returns>A list of all characters that have an applied effect.</returns>
    public IEnumerable<GameCharacterId> GetAllCharactersWithAppliedEffects()
    {
        return appliedEffectsToCharacters.Keys;
    }
    
    /// <summary>
    /// Gets the abilities that are applying effects to a card.
    /// </summary>
    /// <param name="card">The card to check which abilities are applying to it.</param>
    /// <returns>A list of abilities applying effects to the card.</returns>
    public IEnumerable<AbilityId> GetAppliedEffectsForCard(GameCardId card)
    {
        return appliedEffectsToCards.GetValueOrDefault(card, []);
    }
    
    /// <summary>
    /// Gets the abilities that are applying effects to a character.
    /// </summary>
    /// <param name="character">The character to check which abilities are applying to it.</param>
    /// <returns>A list of abilities applying effects to the card.</returns>
    public IEnumerable<AbilityId> GetAppliedEffectsForCharacter(GameCharacterId character)
    {
        return appliedEffectsToCharacters.GetValueOrDefault(character, []);
    }

    /// <summary>
    /// Gets the abilities that are applying effects to a player.
    /// </summary>
    /// <param name="player">The player to check which abilities are applying to them.</param>
    /// <returns>A list of abilities applying effects to the player.</returns>
    public IEnumerable<AbilityId> GetAppliedEffectsForPlayer(Player player)
    {
        return appliedEffectsToPlayers.GetValueOrDefault(player, []);
    }

    /// <summary>
    /// Removes an ability from being an active persistent ability.
    /// </summary>
    /// <param name="abilityId">The ability to remove or inactivate.</param>
    /// <returns>If the ability was successfully removed.</returns>
    public bool RemovePersistentAbilityInstance(AbilityId abilityId)
    {
        return activatedPersistentAbilities.Remove(abilityId);
    }
    
    /// <summary>
    /// Removes an ability from the list of effects applied to a card.
    /// </summary>
    /// <param name="abilityId">The ability to remove from the card's effects.</param>
    /// <param name="cardId">The card to remove the effect from.</param>
    /// <returns>If it was removed, or was not present.</returns>
    public bool RemoveAppliedEffectFromCard(AbilityId abilityId, GameCardId cardId)
    {
        if (appliedEffectsToCards.TryGetValue(cardId, out var appliedEffects))
        {
            var result = appliedEffects.Remove(abilityId);
            if (result && appliedEffects.Count is 0)
            {
                // As the card no longer has applied effects, simply completely remove it from the dictionary.
                appliedEffectsToCards.Remove(cardId);
            }
            
            return result;
        }

        return false;
    }

    /// <summary>
    /// Removes an ability from the list of effects applied to a character.
    /// </summary>
    /// <param name="abilityId">The ability to remove from the character's effects.</param>
    /// <param name="characterId">The character to remove the effect from.</param>
    /// <returns>If it was removed, or was not present.</returns>
    public bool RemoveAppliedEffectFromCharacter(AbilityId abilityId, GameCharacterId characterId)
    {
        if (appliedEffectsToCharacters.TryGetValue(characterId, out var appliedEffects))
        {
            var result = appliedEffects.Remove(abilityId);
            if (result && appliedEffects.Count is 0)
            {
                // As the character no longer has applied effects, simply completely remove it from the dictionary.
                appliedEffectsToCharacters.Remove(characterId);
            }
            
            return result;
        }

        return false;
    }

    /// <summary>
    /// Removes an ability from the list of effects applied to a player.
    /// </summary>
    /// <param name="abilityId">The ability to remove from the player's effects.</param>
    /// <param name="player">The player to remove the effect from.</param>
    /// <returns>If it was removed, or was not present.</returns>
    public bool RemoveAppliedEffectFromPlayer(AbilityId abilityId, Player player)
    {
        if (appliedEffectsToPlayers.TryGetValue(player, out var appliedEffects))
        {
            return appliedEffects.Remove(abilityId);
        }

        return false;
    }
}