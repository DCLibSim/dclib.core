namespace DCLib.Core.Rules.AbilityStateServices.AppliedEffect;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;
using Models;

/// <summary>
/// The applied effects half of the <see cref="AppliedEffectService"/>: tracking which abilities are applying to which cards, characters and players,
/// and the queries, immunity checks and prioritisation over them.
/// </summary>
internal sealed partial class AppliedEffectService
{
    private readonly AppliedEffectTracker appliedEffectTracker = new();

    // A value cache used, so we can avoid re-evaluating the Value Function of an ability during the same game state version.
    private readonly record struct ValueCacheKey(
        AbilityId Self,
        GameCardId? TargetCard,
        GameCharacterId? TargetCharacter,
        Player? TargetPlayer,
        AbilityId? TargetAbility,
        Reason TargetReason);

    private readonly Dictionary<ValueCacheKey, int?> abilityValueCache = new();

    public bool ExistsAppliedEffectForCard(GameCardId cardId,
        AppliedEffect[] appliedEffects,
        GameCardId? targetCard,
        GameCharacterId? targetCharacter,
        Player? targetPlayer,
        AbilityId? targetAbility,
        Reason targetReason)
    {
        return GetAppliedEffectsForCard(cardId, appliedEffects)
            // For applied effects that would check whether an applied effect applies, they should always return 1 or something larger.
            // Null or 0 means that the applied effect does not applied.
            .Any(a => GetAbilityValue(a, targetCard, targetCharacter, targetPlayer, targetAbility, targetReason) is >= 1);
    }
    
    public bool ExistsAppliedEffectForCharacter(GameCharacterId characterId,
        AppliedEffect[] appliedEffects,
        GameCardId? targetCard,
        GameCharacterId? targetCharacter,
        Player? targetPlayer,
        AbilityId? targetAbility,
        Reason targetReason)
    {
        return GetAppliedEffectsForCharacter(characterId, appliedEffects)
            // For applied effects that would check whether an applied effect applies, they should always return 1 or something larger.
            // Null or 0 means that the applied effect does not applied.
            .Any(a => GetAbilityValue(a, targetCard, targetCharacter, targetPlayer, targetAbility, targetReason) is >= 1);
    }
    
    public bool ExistsAppliedEffectForPlayer(Player player,
        AppliedEffect[] appliedEffects,
        GameCardId? targetCard,
        GameCharacterId? targetCharacter,
        Player? targetPlayer,
        AbilityId? targetAbility,
        Reason targetReason)
    {
        return GetAppliedEffectsForPlayer(player, appliedEffects)
            // For applied effects that would check whether an applied effect applies, they should always return 1 or something larger.
            // Null or 0 means that the applied effect does not applied.
            .Any(a => GetAbilityValue(a, targetCard, targetCharacter, targetPlayer, targetAbility, targetReason) is >= 1);
    }
    
    public IEnumerable<RegisteredAbility> GetAppliedEffectsForCard(GameCardId card, params AppliedEffect[] appliedEffects)
    {
        UpdateAppliedEffects();
        return FilterForRegisteredAppliedEffects(appliedEffectTracker.GetAppliedEffectsForCard(card), appliedEffects)
            .Where(a => IsApplicableDespiteImmunity(a, card));
    }

    public IEnumerable<RegisteredAbility> GetAppliedEffectsForCharacter(GameCharacterId character, params AppliedEffect[] appliedEffects)
    {
        UpdateAppliedEffects();
        return FilterForRegisteredAppliedEffects(appliedEffectTracker.GetAppliedEffectsForCharacter(character), appliedEffects)
            .Where(a => IsApplicableDespiteImmunity(a, character));
    }

    public IEnumerable<RegisteredAbility> GetAppliedEffectsForPlayer(Player player, params AppliedEffect[] appliedEffects)
    {
        UpdateAppliedEffects();
        return FilterForRegisteredAppliedEffects(appliedEffectTracker.GetAppliedEffectsForPlayer(player), appliedEffects);
    }

    public RegisteredAbility? GetLastAppliedEffectsForCard(GameCardId card, AppliedEffect appliedEffect)
    {
        // There is no UpdateAppliedEffects() here, as GetAppliedEffectsForCard already updates them before returning the effects.
        return GetPrioritised(card, GetAppliedEffectsForCard(card, appliedEffect));
    }

    public RegisteredAbility? GetLastAppliedEffectsForCharacter(GameCharacterId character, AppliedEffect appliedEffect)
    {
        // There is no UpdateAppliedEffects() here, as GetAppliedEffectsForCharacter already updates them before returning the effects.
        return GetPrioritised(character, GetAppliedEffectsForCharacter(character, appliedEffect));
    }

    public RegisteredAbility? GetLastAppliedEffectsForPlayer(Player player, AppliedEffect appliedEffect)
    {
        // There is no UpdateAppliedEffects() here, as GetAppliedEffectsForPlayer already updates them before returning the effects.
        return GetPrioritised(player, GetAppliedEffectsForPlayer(player, appliedEffect));
    }

    public RegisteredAbility GetPrioritisedAppliedEffect(AbilityHandler target, params RegisteredAbility[] appliedEffects)
    {
        if (appliedEffects.Length is 0)
        {
            throw new IndexOutOfRangeException($"No applied effects provided for target '{target}'");
        }

        if (appliedEffects.Length is 1)
        {
            return appliedEffects[0];
        }
        
        return appliedEffects.Max(Comparer<RegisteredAbility>.Create(CompareAbilities))!;

        // 1 = x comes later, -1 = y comes later.
        int CompareAbilities(RegisteredAbility x, RegisteredAbility y)
        {
            // Check whether one ability or the other is a persistent ability (not granted by another effect).
            var xPersistent = IsPersistent(x);
            var yPersistent = IsPersistent(y);

            // If only one of the abilities is persistent, return that ability as having a higher priority.
            if (xPersistent != yPersistent)
            {
                // If x is persistent, then it takes priority. If it is not, y takes priority.
                return xPersistent ? 1 : -1;
            }
            
            if (xPersistent)
            {
                // If both are persistent, we want to check which one was turned active last.
                var persistentCompareResult = appliedEffectTracker.ComparePersistencePriority(x.AbilityIdentifier, y.AbilityIdentifier);
                if (persistentCompareResult != 0)
                {
                    // If the result is not 0, they have a different priority and can be returned.
                    return persistentCompareResult;
                }
            }

            // If both are not persistent, we can skip straight to comparing which was registered later.
            // There is currently no official ruling situation, where two persistent abilities of the same applied effect can affect the same character(s)
            // and also apply different values.
            // So for now, we simply re-use the registered order which guarantees a difference but is not reliable for non-granted abilities.
            // Check which was registered later between the two abilities were registered.
            return abilityRepository.CompareContinuousRegisteredOrder(x.AbilityIdentifier, y.AbilityIdentifier);
        }
    }

    public int? GetAbilityValue(
        RegisteredAbility ability,
        GameCardId? targetCard,
        GameCharacterId? targetCharacter,
        Player? targetPlayer,
        AbilityId? targetAbility,
        Reason targetReason)
    {
        // Implemented caching, if the caching is not efficient or causes issues we can swap to a straight run evaluation method.
        // For now the cache is implemented in case a value function calls Game Functions to retrieve other information.
        var cacheKey = new ValueCacheKey(ability.AbilityIdentifier, targetCard, targetCharacter, targetPlayer, targetAbility, targetReason);
        if (abilityValueCache.TryGetValue(cacheKey, out var value))
        {
            return value;
        }

        // An ability without a Value function is cached as null.
        var evaluatedValue = ability.Value?.Invoke(ability.AbilityIdentifier, targetCard, targetCharacter, targetPlayer, targetAbility, targetReason);
        abilityValueCache[cacheKey] = evaluatedValue;
        return evaluatedValue;
    }

    private void AddAppliedEffectsByAbility(RegisteredAbility ability)
    {
        if (IsPersistent(ability))
        {
            // If it is a persistent ability, we need to track at what point in the game state it became active.
            appliedEffectTracker.AddAbilityAsPersistent(ability.AbilityIdentifier, gameStateVersionCache);
        }
        
        // If the ability does not have a field effect or does not have a Target, then it will only ever apply to itself.
        if (!ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Field))
        {
            service.GetHandler(ability).Match(
                card => appliedEffectTracker.AddAppliedEffectToCard(ability.AbilityIdentifier, card),
                character => appliedEffectTracker.AddAppliedEffectToCharacter(ability.AbilityIdentifier, character),
                player => appliedEffectTracker.AddAppliedEffectToPlayer(ability.AbilityIdentifier, player));
            return;
        }

        var abilityHandlerPlayer = service.GetHandlerPlayer(ability);
        if (ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Player))
        {
            foreach (var player in GetTargetedPlayers(ability, abilityHandlerPlayer))
            {
                appliedEffectTracker.AddAppliedEffectToPlayer(ability.AbilityIdentifier, player);
            }
        }

        // If the ability does not affect a player, get all matching cards and characters to its targeting condition.
        // Then add the effect to all of those cards or characters.
        var matchingCards = queryFieldService.GetMatchingCardsForAppliedEffects(
            referencePlayer: abilityHandlerPlayer,
            locationSelf: ability.TargetLocation.Owner,
            locationOpponent: ability.TargetLocation.Opponent,
            filter: card => EvaluateTarget(ability, card.GlobalId, null, null, null));
        foreach (var card in matchingCards)
        {
            appliedEffectTracker.AddAppliedEffectToCard(ability.AbilityIdentifier, card.GlobalId);
        }

        var matchingCharacters = queryFieldService.GetMatchingCharacters(
            referencePlayer: abilityHandlerPlayer,
            locationSelf: ability.TargetLocation.Owner,
            locationOpponent: ability.TargetLocation.Opponent,
            filter: character => EvaluateTarget(ability, null, character.CharacterIdentifier, null, null));
        foreach (var character in matchingCharacters)
        {
            appliedEffectTracker.AddAppliedEffectToCharacter(ability.AbilityIdentifier, character.CharacterIdentifier);
        }
    }

    private static bool BypassesImmunity(RegisteredAbility ability)
    {
        // If the ability is an immune to effect, or it has the rule modifier always bypasses immunity.
        // No established ruling covers conflicting immunity effects.
        // We allow immunity effects to bypass one another to prevent circular dependencies, allowing multiple immunity effects to coexist.
        return ability.Effect is AppliedEffect.ImmuneToEffect || ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Rule);
    }

    private static bool EvaluateTarget(Ability ability, GameCardId? targetCard, GameCharacterId? targetCharacter, Player? targetPlayer, AbilityId? targetAbility)
    {
        // If the ability has no target function, we treat every available target as satisfying the condition.
        // Otherwise, evaluate the target function against the targets.
        return ability.Target is null || ability.Target(ability.AbilityIdentifier, targetCard, targetCharacter, targetPlayer, targetAbility);
    }

    private IEnumerable<RegisteredAbility> FilterForRegisteredAppliedEffects(IEnumerable<AbilityId> abilityIds, params AppliedEffect[] appliedEffects)
    {
        return abilityIds
            .Select(abilityRepository.GetRegisteredAbilityById)
            .OfType<RegisteredAbility>()
            .Where(ability => appliedEffects.Contains(ability.Effect));
    }

    private RegisteredAbility? GetPrioritised(AbilityHandler target, IEnumerable<RegisteredAbility> appliedEffects)
    {
        var abilities = appliedEffects.ToArray();
        return abilities.Length > 0 ? GetPrioritisedAppliedEffect(target, abilities) : null;
    }

    private IEnumerable<Player> GetTargetedPlayers(RegisteredAbility ability, Player? handlerPlayer = null)
    {
        // If the ability affects a player, we check that the target location is not 0 (which indicates it doesn't target said player at all).
        // If not 0, we add the effect to the appropriate player(s) based on the target location flags.
        handlerPlayer ??= service.GetHandlerPlayer(ability);
        if (ability.TargetLocation.Owner > Location.Unknown)
        {
            yield return handlerPlayer.Value;
        }

        if (ability.TargetLocation.Opponent > Location.Unknown)
        {
            yield return Player.InvertPlayer(handlerPlayer.Value);
        }
    }

    private bool IsApplicableDespiteImmunity(RegisteredAbility ability, GameCardId card)
    {
        if (BypassesImmunity(ability))
        {
            return true;
        }

        // Applied Effects evaluated should inherently be negating-style (prevention) effects, meaning a value of 1 means that it invalidates the ability.
        // Check that all immunities resolve to 0.
        var immuneEffectsForCard = GetAppliedEffectsForCard(card, AppliedEffect.ImmuneToEffect);
        return immuneEffectsForCard.All(a =>
            GetAbilityValue(a, card, null, null, ability.AbilityIdentifier, Reason.None) is null or 0);
    }

    private bool IsApplicableDespiteImmunity(RegisteredAbility ability, GameCharacterId character)
    {
        if (BypassesImmunity(ability))
        {
            return true;
        }

        // Applied Effects evaluated should inherently be negating-style (prevention) effects, meaning a value of 1 means that it invalidates the ability.
        // Check that all immunities resolve to 0.
        var immuneEffectsForCharacter = GetAppliedEffectsForCharacter(character, AppliedEffect.ImmuneToEffect);
        return immuneEffectsForCharacter.All(a =>
            GetAbilityValue(a, null, character, null, ability.AbilityIdentifier, Reason.None) is null or 0);
    }

    private void RemoveAppliedEffectsFromAbility(RegisteredAbility ability)
    {
        var abilityHandler = service.GetHandler(ability);
        if (!ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Field)
            && abilityHandler.IsCharacter
            && CharacterIsRemovedState(abilityHandler.AsCharacter))
        {
            // A removed character keeps its already-applied self effects frozen.
            return;
        }

        if (IsPersistent(ability))
        {
            // If the ability is a persistent ability, we should remove it from the version tracking because it is no longer active.
            appliedEffectTracker.RemovePersistentAbilityInstance(ability.AbilityIdentifier);
        }
        
        // If the ability does not have a field effect, then it will only ever apply to itself.
        if (!ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Field))
        {
            var result = abilityHandler.Match(
                card => appliedEffectTracker.RemoveAppliedEffectFromCard(ability.AbilityIdentifier, card),
                character => appliedEffectTracker.RemoveAppliedEffectFromCharacter(ability.AbilityIdentifier, character),
                player => appliedEffectTracker.RemoveAppliedEffectFromPlayer(ability.AbilityIdentifier, player));

            if (!result && (ability.AbilityTypeModifier & AbilityTypeModifier.CharacterFromCard) > 0)
            {
                // As the character and the card relationship may have been cleared, we should just completely clear it out.
                RemoveAppliedEffectFromAllCharacters(ability.AbilityIdentifier);
            }
            
            return;
        }
        
        if (ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Player))
        {
            foreach (var player in GetTargetedPlayers(ability))
            {
                appliedEffectTracker.RemoveAppliedEffectFromPlayer(ability.AbilityIdentifier, player);
            }
        }

        // If the ability does not affect a player, find all instances where the ability was applied to a card or character, and remove the ability.
        RemoveAppliedEffectFromAllCards(ability.AbilityIdentifier);
        RemoveAppliedEffectFromAllCharacters(ability.AbilityIdentifier);
    }

    private void RemoveAppliedEffectFromAllCards(AbilityId abilityId)
    {
        // Iterates through all character-based applied effects and removes any instance of the ability.
        foreach (var card in appliedEffectTracker.GetAllCardsWithAppliedEffects())
        {
            appliedEffectTracker.RemoveAppliedEffectFromCard(abilityId, card);
        }
    }

    private void RemoveAppliedEffectFromAllCharacters(AbilityId abilityId)
    {
        // Iterates through all character-based applied effects and removes any instance of the ability.
        foreach (var character in appliedEffectTracker.GetAllCharactersWithAppliedEffects())
        {
            if (CharacterIsRemovedState(character))
            {
                // As the character is removed, we don't want to make changes to it.
                continue;
            }
            
            appliedEffectTracker.RemoveAppliedEffectFromCharacter(abilityId, character);
        }
    }
}
