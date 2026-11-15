namespace DCLib.Core.Rules.Repositories.AbilityRepository;

using Abstractions.Models;
using Abstractions.Types;
using EffectFlagRepository;
using EffectFlagRepository.Models;
using Models;
using Rules.Models;

internal partial class AbilityRepository
{
    /// <summary>
    /// A repository for handling the activation counts for abilities.
    /// </summary>
    private readonly IActivationCountRepository activationCountRepository = new EffectFlagRepository();
    
    /// <summary>
    /// A list of registered continuous abilities to track.
    /// </summary>
    private readonly List<RegisteredAbility> continuousAbilities = [];

    /// <summary>
    /// A list of registered digivolution condition abilities to track.
    /// </summary>
    private readonly List<RegisteredAbility> digivolveAbilities = [];

    /// <summary>Z
    /// A list of registered abilities that can be manually activated in an open game state.
    /// </summary>
    private readonly List<RegisteredAbility> activatedAbilities = [];

    /// <summary>
    /// Registered triggered non-immediate abilities, organised by event.
    /// </summary>
    private readonly TriggeredAbilityList triggeredAbilities = [];

    /// <summary>
    /// Registered immediate abilities, organised by event.
    /// </summary>
    private readonly TriggeredAbilityList immediateAbilities = [];

    /// <summary>
    /// A list of abilities that only activate but don't trigger.
    /// Currently, only used for [Security] effects.
    /// </summary>
    private readonly List<RegisteredAbility> securityAbilities = [];

    /// <summary>
    /// A list of abilities that may be activated during the [Counter] timing.
    /// </summary>
    private readonly List<RegisteredAbility> counterAbilities = [];

    /// <summary>
    /// Registered event hooks, organised by event.
    /// </summary>
    private readonly TriggeredAbilityList eventHooks = [];

    /// <summary>
    /// Unregistered abilities that haven't been assigned to a handler yet.
    /// These are not tracked in the main ability lists.
    /// </summary>
    /// <remarks>
    /// We do not track them as part of the main ability lists because there is no reason
    /// to track them.
    /// </remarks>
    private readonly Dictionary<AbilityId, Ability> unregisteredAbilities = new();

    /// <summary>
    /// Tracks the abilities that will skip a number of resets.
    /// </summary>
    /// <remarks>
    /// Should be ignored when an ability is specifically called out to be removed.
    /// </remarks>
    private readonly Dictionary<AbilityId, int> abilityResetCountdown = new();

    /// <summary>
    /// Tracks abilities that must be reset for specific trigger events.
    /// </summary>
    private readonly Dictionary<ResetEvent, List<AbilityId>> abilitiesToReset
        = Enum.GetValues<ResetEvent>().ToDictionary(v => v, _ => new List<AbilityId>());
    
    private readonly Dictionary<GameCharacterId, List<HandlerEffectGroup>> additionalActivationCountResetsByCharacter = new();

    /// <summary>
    /// Gets the abilities that reset on a single timing, adding the timing if it is a custom one the engine has not seen before.
    /// </summary>
    private List<AbilityId> ResetList(ResetEvent resetEvent)
    {
        if (!abilitiesToReset.TryGetValue(resetEvent, out var list))
        {
            list = [];
            abilitiesToReset[resetEvent] = list;
        }

        return list;
    }
}