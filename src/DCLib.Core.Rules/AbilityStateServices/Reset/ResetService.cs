namespace DCLib.Core.Rules.AbilityStateServices.Reset;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Repositories.AbilityRepository;
using DCLib.Core.Rules.Repositories.EffectFlagRepository;

internal sealed class ResetService : IResetService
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