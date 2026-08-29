namespace DCLib.Core.Rules.StateServices;

using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using Repositories.AbilityRepository;
using Repositories.EffectFlagRepository;

/// <summary>
/// Resets all abilities, effect flags, and activation counts upon reaching a reset event.
/// </summary>
internal sealed class ResetService
{
    private readonly IAbilityRepository abilityRepository;
    private readonly IEffectFlagRepository effectFlagRepository;

    public ResetService(IAbilityRepository abilityRepository, IEffectFlagRepository effectFlagRepository)
    {
        this.abilityRepository = abilityRepository;
        this.effectFlagRepository = effectFlagRepository;
    }

    public void ResetAllForEvent(ResetEvent resetEvent)
    {
        abilityRepository.ResetAbilities(resetEvent);
        abilityRepository.ResetActivationCounts(resetEvent);
        effectFlagRepository.ResetEffectFlags(resetEvent);
    }

    public void ResetEventForCards(IEnumerable<GameCardId> cards, ResetEvent resetEvent)
    {
        var asHandlerList = cards.Select(c => (AbilityHandler) c);
        abilityRepository.ResetAbilitiesForHandlers(asHandlerList, resetEvent);
        abilityRepository.ResetActivationCountsForHandlers(asHandlerList, resetEvent);
        effectFlagRepository.ResetEffectFlagsForHandlers(asHandlerList, resetEvent);
    }

    public void ResetEventForCharacters(IEnumerable<GameCharacterId> characters, ResetEvent resetEvent)
    {
        var asHandlerList = characters.Select(c => (AbilityHandler) c);
        abilityRepository.ResetAbilitiesForHandlers(asHandlerList, resetEvent);
        abilityRepository.ResetActivationCountsForHandlers(asHandlerList, resetEvent);
        effectFlagRepository.ResetEffectFlagsForHandlers(asHandlerList, resetEvent);
    }
}