namespace DCLib.Core.Rules.AbilityStateServices.AppliedEffect;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.BaseQueryServices.Abilities;
using DCLib.Core.Rules.BaseQueryServices.Field;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.GameCardRepository;
using DCLib.Core.Rules.Repositories.GameCharacterRepository;
using DCLib.Core.Rules.Repositories.GameFieldRepository;
using DCLib.Core.Rules.Repositories.GameStateChangeTracker;

internal sealed partial class AppliedEffectService : IAppliedEffectService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IQueryAbilityService service;
    private readonly IGameCardRepository gameCardRepository;
    private readonly IGameCharacterRepository gameCharacterRepository;
    private readonly IGameFieldRepository gameFieldRepository;
    private readonly IGameStateChangeTracker gameStateChangeTracker;
    private readonly IQueryFieldService queryFieldService;

    /// <summary>
    /// A list of registered abilities that were found to be active in the last check, used to compare which abilities are newer.
    /// </summary>
    private readonly HashSet<RegisteredAbility> previouslyActiveAbilities = [];

    // The version cache so we can track the version number of the game state, in case we have an issue.
    private int gameStateVersionCache = 0;

    public AppliedEffectService(
        IAbilityRepository abilityRepository,
        IQueryAbilityService service,
        IGameCardRepository gameCardRepository,
        IGameCharacterRepository gameCharacterRepository,
        IGameFieldRepository gameFieldRepository,
        IGameStateChangeTracker gameStateChangeTracker,
        IQueryFieldService queryFieldService)
    {
        this.abilityRepository = abilityRepository;
        this.service = service;
        this.gameCardRepository = gameCardRepository;
        this.gameCharacterRepository = gameCharacterRepository;
        this.gameFieldRepository = gameFieldRepository;
        this.gameStateChangeTracker = gameStateChangeTracker;
        this.queryFieldService = queryFieldService;
    }

    public IEnumerable<RegisteredAbility> GetActiveContinuousAbilities()
    {
        UpdateAppliedEffects();
        return previouslyActiveAbilities;
    }

    public bool IsActive(RegisteredAbility ability, EventProperties? eventProperties = null)
    {
        if (ability.AbilityType is not AbilityType.Continuous)
        {
            return false;
        }

        var isHandlerLocation = service.IsHandlerInLocation(ability);
        var isSatisfyCondition = service.IsSatisfyCondition(ability, eventProperties);
        return isHandlerLocation && isSatisfyCondition;
    }

    public static bool IsPersistent(RegisteredAbility ability)
    {
        // An ability is classified as a persistent ability as long as it's a Continuous Ability, and was not granted by another ability.
        // Note, these abilities will typically have a Timing attached. However, we do not plan to use the timings category for any rules mechanics.
        // If rules change, or a card can grant a persistent ability we can use the Timings Category as the check instead.
        return ability.AbilityType is AbilityType.Continuous && !ability.AbilityTypeModifier.HasFlag(AbilityTypeModifier.Granted);
    }

    private bool CharacterIsRemovedState(GameCharacterId character)
    {
        // Check if a character is currently removed from the field, but saved for ability resolution purposes.
        // If a character is in this state, we want to make sure its continuous abilities don't change, neither its copied abilities nor applied effects.
        return gameFieldRepository.GetCharacterLocation(character).HasFlag(Location.Removed);
    }

    private List<RegisteredAbility> GetActiveRegisteredAbilities(EventProperties? eventProperties = null)
    {
        return abilityRepository.GetContinuousAbilities()
            .Where(ability => IsActive(ability, eventProperties))
            .ToList();
    }

    private static bool IsCopyingAbility(RegisteredAbility ability)
    {
        // A grant ability is one of two applied effects that are meant to create new abilities at a continuous lifecycle.
        return ability.Effect is AppliedEffect.GrantAbilities or AppliedEffect.DuplicateAsStackAbility;
    }

    private void UpdateAppliedEffects(EventProperties? eventProperties = null)
    {
        int changes;
        do
        {
            abilityValueCache.Clear();
            changes = UpdateAppliedEffectsSingle(eventProperties);
            if (changes > 0)
            {
                // If new continuous abilities have been activated, this can change the game state and change the conditions for other applied effects.
                // So re-run the applied effect service.
                gameStateChangeTracker.MarkChanged();
            }
        } while (changes > 0);
    }

    private HashSet<AbilityId> GetRegisteredContinuousAbilityIds()
    {
        return abilityRepository.GetContinuousAbilities().Select(ability => ability.AbilityIdentifier).ToHashSet();
    }

    private int UpdateAppliedEffectsSingle(EventProperties? eventProperties = null)
    {
        if (gameStateVersionCache >= gameStateChangeTracker.Version)
        {
            // As the game state has not updated, we do not need to update the applied effects.
            return 0;
        }
        
        gameStateVersionCache = gameStateChangeTracker.Version;

        var changes = 0;
        var activeContinuousAbilities = GetActiveRegisteredAbilities(eventProperties)
            .OrderByDescending(IsCopyingAbility)
            .ToHashSet();
        
        // Remove applied effects that no longer apply.
        var removedAbilities = previouslyActiveAbilities.Where(aId => activeContinuousAbilities.All(a => a != aId));
        foreach (var ability in removedAbilities)
        {
            previouslyActiveAbilities.Remove(ability);
            if (IsCopyingAbility(ability))
            {
                RemoveAbilitiesCopiedBy(ability);
            }
            else
            {
                RemoveAppliedEffectsFromAbility(ability);
            }
            
            changes++;
        }
        
        // Get the applied effects that remained active, that we need to update. Only Field-type applied effects need to be updated, as non-Fields have no targets to
        // update against and only target the handler itself.
        var remainingActiveAbilities = activeContinuousAbilities.Where(previouslyActiveAbilities.Contains);
        foreach (var ability in remainingActiveAbilities)
        {
            if (IsCopyingAbility(ability))
            {
                // A copying ability that stays active can still register or unregister copies, for example when its value changes.
                // Those copies are not part of this pass's snapshot, so count it as a change to have the next pass apply them.
                // Only the set of registered continuous abilities counts: copying can rewrite unchanged state on every pass, which must not loop.
                var continuousBeforeCopying = GetRegisteredContinuousAbilityIds();
                AddCopiedAbilitiesByAbility(ability);
                if (!continuousBeforeCopying.SetEquals(GetRegisteredContinuousAbilityIds()))
                {
                    changes++;
                }
            }
            else
            {
                RemoveAppliedEffectsFromAbility(ability);
                AddAppliedEffectsByAbility(ability);
            }
        }
        
        
        // Handle applying all new applied effects from the list of new abilities that weren't meeting their condition before.
        foreach (var ability in activeContinuousAbilities.Except(remainingActiveAbilities))
        {
            previouslyActiveAbilities.Add(ability);
            if (IsCopyingAbility(ability))
            {
                AddCopiedAbilitiesByAbility(ability);
            }
            else
            {
                AddAppliedEffectsByAbility(ability);
            }

            changes++;
        }

        return changes;
    }
}
