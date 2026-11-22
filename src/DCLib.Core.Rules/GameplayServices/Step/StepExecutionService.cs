namespace DCLib.Core.Rules.GameplayServices.Step;

using AbilityActivationService.Activate;
using AbilityStateServices.AbilityStep;
using Abstractions.Exceptions;
using Abstractions.Models;
using Abstractions.Types;
using DerivedQueryServices.Cards;
using Play;
using Procedure;
using Repositories.AbilityRepository;

/// <summary>
/// Performs the plays and procedures an ability recorded as steps, all at once.
/// </summary>
internal interface IStepExecutionService
{
    /// <summary>
    /// Takes every step recorded by the currently activating ability and performs them, merging steps that
    /// are the same action into a single event: their targets are combined, their override costs are summed,
    /// and each merged group goes through one interrupt window, one cost payment and one trigger.
    /// </summary>
    /// <remarks>
    /// Play steps merge when they have the same player, location and whether they override the cost.
    /// Procedure steps merge when they are for the same procedure ability and the same cost-override state.
    /// Different groups are performed separately, in the order their first step was recorded.
    /// The steps are removed as they are taken, so calling this twice does not perform anything twice.
    /// Steps that are never executed are discarded when the ability finishes activating.
    /// </remarks>
    /// <param name="cancellationToken">Cancels the steps.</param>
    /// <returns>The number of merged groups that were performed successfully.</returns>
    /// <exception cref="InvalidGameOperationException">No ability is currently activating to own the steps.</exception>
    public Task<int> ExecuteSteps(CancellationToken cancellationToken = default);
}

/// <inheritdoc />
internal sealed class StepExecutionService : IStepExecutionService
{
    private readonly IAbilityActivateService abilityActivateService;
    private readonly IAbilityRepository abilityRepository;
    private readonly IAbilityStepService abilityStepService;
    private readonly PlayCardService playCardService;
    private readonly IProcedureActionService procedureActionService;
    private readonly IQueryCardService queryCardService;

    public StepExecutionService(
        IAbilityActivateService abilityActivateService,
        IAbilityRepository abilityRepository,
        IAbilityStepService abilityStepService,
        PlayCardService playCardService,
        IProcedureActionService procedureActionService,
        IQueryCardService queryCardService)
    {
        this.abilityActivateService = abilityActivateService;
        this.abilityRepository = abilityRepository;
        this.abilityStepService = abilityStepService;
        this.playCardService = playCardService;
        this.procedureActionService = procedureActionService;
        this.queryCardService = queryCardService;
    }

    /// <inheritdoc />
    public async Task<int> ExecuteSteps(CancellationToken cancellationToken = default)
    {
        var owner = abilityActivateService.GetCurrentlyActivatingAbility()
            ?? throw new InvalidGameOperationException("Steps can only be executed while an ability is activating.");

        var steps = abilityStepService.TakeSteps(owner.AbilityIdentifier);
        var succeeded = 0;

        // GroupBy keeps groups in order of their first element, so groups run in the order they were recorded.
        foreach (var group in steps.GroupBy(GroupKey))
        {
            var merged = Merge(group);
            if (await Perform(merged, cancellationToken))
            {
                succeeded++;
            }
        }

        return succeeded;
    }

    private static (AbilityStepKind, AbilityId?, Player?, Location?, bool) GroupKey(AbilityStep step) =>
        (step.Kind, step.ProcedureAbility, step.PlayToField, step.PlayLocation, step.OverrideCost.HasValue);

    private static AbilityStep Merge(IEnumerable<AbilityStep> group)
    {
        var steps = group.ToList();
        return steps[0] with
        {
            TargetCards = [.. steps.SelectMany(s => s.TargetCards).Distinct()],
            TargetCharacters = [.. steps.SelectMany(s => s.TargetCharacters).Distinct()],
            OverrideCost = steps[0].OverrideCost.HasValue ? steps.Sum(s => s.OverrideCost!.Value) : null,
        };
    }

    private async Task<bool> Perform(AbilityStep step, CancellationToken cancellationToken)
    {
        switch (step.Kind)
        {
            case AbilityStepKind.Play:
                var cards = step.TargetCards.Select(queryCardService.GetCardById).ToList();
                var played = await playCardService.PlayCards(
                    cards,
                    step.PlayToField!.Value,
                    step.PlayLocation,
                    step.OverrideCost,
                    cancellationToken);
                return played > 0;

            case AbilityStepKind.Procedure:
                var procedure = abilityRepository.GetRegisteredAbilityById(step.ProcedureAbility!.Value)
                    ?? throw new InvalidGameOperationException($"The procedure ability {step.ProcedureAbility} is no longer registered.");
                return await procedureActionService.PerformProcedure(
                    procedure,
                    step.TargetCards,
                    step.TargetCharacters,
                    step.OverrideCost,
                    cancellationToken);

            default:
                throw new ArgumentOutOfRangeException(nameof(step), step.Kind, "Unknown step kind.");
        }
    }
}
