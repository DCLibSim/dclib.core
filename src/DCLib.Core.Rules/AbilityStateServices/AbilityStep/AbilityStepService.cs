namespace DCLib.Core.Rules.AbilityStateServices.AbilityStep;

using Abstractions.Models;
using Abstractions.Types;

/// <summary>
/// A service used to record when an ability has requested to store a future procedure as a step instead.
/// This is then meant to be completed by a consuming service.
/// </summary>
internal interface IAbilityStepService
{
    public void AddStep<T>(AbilityId abilityIdentifier, TriggerEvent triggerEvent, T arguments);

    public IEnumerable<T>? GetAllSteps<T>(AbilityId abilityIdentifier, TriggerEvent triggerEvent);

    public void Clear(AbilityId abilityIdentifier);
}

internal sealed class AbilityStepService : IAbilityStepService
{
    private readonly Dictionary<AbilityId, Dictionary<TriggerEvent, List<object>>> steps = [];

    /// <inheritdoc />
    public void AddStep<T>(AbilityId abilityIdentifier, TriggerEvent triggerEvent, T arguments)
    {
        ArgumentNullException.ThrowIfNull(arguments);

        if (!steps.TryGetValue(abilityIdentifier, out var eventSteps))
        {
            eventSteps = [];
            steps.Add(abilityIdentifier, eventSteps);
        }

        if (!eventSteps.TryGetValue(triggerEvent, out var argumentsList))
        {
            argumentsList = [];
            eventSteps.Add(triggerEvent, argumentsList);
        }

        argumentsList.Add(arguments);
    }

    /// <inheritdoc />
    public IEnumerable<T>? GetAllSteps<T>(AbilityId abilityIdentifier, TriggerEvent triggerEvent)
    {
        if (!steps.TryGetValue(abilityIdentifier, out var eventSteps)
            || !eventSteps.TryGetValue(triggerEvent, out var argumentsList))
        {
            return null;
        }

        return argumentsList.OfType<T>();
    }

    /// <inheritdoc />
    public void Clear(AbilityId abilityIdentifier)
    {
        steps.Remove(abilityIdentifier);
    }
}