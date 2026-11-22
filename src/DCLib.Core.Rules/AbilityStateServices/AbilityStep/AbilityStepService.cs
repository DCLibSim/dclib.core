namespace DCLib.Core.Rules.AbilityStateServices.AbilityStep;

using Abstractions.Models;
using Abstractions.Types;

/// <summary>
/// Records the plays and procedures an ability has asked to defer, so that they can be performed together
/// as one event later instead of one at a time.
/// </summary>
/// <remarks>
/// Steps are owned by the ability that is activating when they are recorded. Executing them is always an
/// explicit call (see <c>IStepExecutionService</c>). When an ability finishes activating, any steps it
/// never executed are discarded, without being executed, by <see cref="Clear"/>.
/// </remarks>
internal interface IAbilityStepService
{
    /// <summary>
    /// Records a step for the ability that owns it.
    /// </summary>
    /// <param name="owner">The ability that is recording the step, normally the currently activating ability.</param>
    /// <param name="step">The step to record.</param>
    public void AddStep(AbilityId owner, AbilityStep step);

    /// <summary>
    /// Returns every step recorded for the ability, in the order they were added, and removes them
    /// so the same step cannot be executed twice.
    /// </summary>
    /// <param name="owner">The ability whose steps to take.</param>
    /// <returns>The recorded steps, or an empty list if there are none.</returns>
    public IReadOnlyList<AbilityStep> TakeSteps(AbilityId owner);

    /// <summary>
    /// Discards every step recorded for the ability without executing them.
    /// </summary>
    /// <param name="owner">The ability whose steps to discard.</param>
    public void Clear(AbilityId owner);
}

/// <inheritdoc />
internal sealed class AbilityStepService : IAbilityStepService
{
    private readonly Dictionary<AbilityId, List<AbilityStep>> steps = [];

    /// <inheritdoc />
    public void AddStep(AbilityId owner, AbilityStep step)
    {
        ArgumentNullException.ThrowIfNull(step);

        if (!steps.TryGetValue(owner, out var ownerSteps))
        {
            ownerSteps = [];
            steps.Add(owner, ownerSteps);
        }

        ownerSteps.Add(step);
    }

    /// <inheritdoc />
    public IReadOnlyList<AbilityStep> TakeSteps(AbilityId owner)
    {
        if (!steps.Remove(owner, out var ownerSteps))
        {
            return [];
        }

        return ownerSteps;
    }

    /// <inheritdoc />
    public void Clear(AbilityId owner)
    {
        steps.Remove(owner);
    }
}
