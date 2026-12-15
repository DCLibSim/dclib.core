namespace DCLib.Core.Rules.Repositories.AbilityRepository;

using Abstractions.Models;
using Abstractions.Types;
using DerivedAbilityServices.Activate.Models;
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
    /// A list of abilities that are currently activating, abilities that have finished activating should be removed from this list.
    /// It is not automatically maintained.
    /// </summary>
    private readonly List<AbilityId> currentlyActivatingAbilities = [];

    /// <summary>
    /// The procedures that are currently being performed, innermost last. Procedures do not activate, so they are not in
    /// <see cref="currentlyActivatingAbilities"/>. It is not automatically maintained.
    /// </summary>
    private readonly List<ExecutingProcedure> executingProcedures = [];
    
    /// <summary>
    /// A list of registered continuous abilities to track.
    /// </summary>
    private readonly List<RegisteredAbility> continuousAbilities = [];

    /// <summary>
    /// A list of registered procedures to track.
    /// </summary>
    private readonly List<RegisteredAbility> procedureAbilities = [];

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
}