namespace DCLib.Core.Rules.Repositories.EffectFlagRepository;

using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using Models;

/// <summary>
/// The implementation of the <see cref="IFlagRepository"/>, that can be used for both Activation Counts and Effect Flags.
/// </summary>
internal sealed class EffectFlagRepository : IEffectFlagRepository, IActivationCountRepository
{
    private readonly Dictionary<HandlerEffectGroup, int> registeredEffectFlags = new();
    private readonly Dictionary<GlobalEffectGroup, int> registeredGlobalFlags = new();

    private readonly Dictionary<HandlerEffectGroup, int> effectFlagResetCountdown = new();
    private readonly Dictionary<GlobalEffectGroup, int> globalFlagResetCountdown = new();

    private readonly Dictionary<ResetEvent, HashSet<HandlerEffectGroup>> resetEffectFlags = new();

    private readonly Dictionary<ResetEvent, HashSet<GlobalEffectGroup>> resetGlobalFlags = new();

    public int GetEffectFlag(HandlerEffectGroup handlerEffectFlag)
    {
        return registeredEffectFlags.GetValueOrDefault(handlerEffectFlag, 0);
    }

    public int GetGlobalEffectFlag(GlobalEffectGroup globalEffectFlag)
    {
        return registeredGlobalFlags.GetValueOrDefault(globalEffectFlag, 0);
    }

    public bool RegisterEffectFlag(HandlerEffectGroup handlerEffectFlag, ResetInformation? resetInformation = null)
    {
        // Register the effect flag as 1, otherwise increment it if it has already been registered.
        if (!registeredEffectFlags.TryAdd(handlerEffectFlag, 1))
        {
            registeredEffectFlags[handlerEffectFlag] += 1;
        }

        // Set up the reset for this increment, if there is a reset value.
        if (resetInformation is null || resetInformation.ResetEvent <= 0)
        {
            return true;
        }

        // Add the countdown or reset the countdown.
        if (resetInformation.Countdown > 0 && !effectFlagResetCountdown.TryAdd(handlerEffectFlag, resetInformation.Countdown))
        {
            effectFlagResetCountdown[handlerEffectFlag] = resetInformation.Countdown;
        }

        // Set up the reset events for the handler effect flag.
        var resetEvents = Enum.GetValues<ResetEvent>().Where(ev => (resetInformation.ResetEvent & ev) > 0);
        foreach (var singleResetEvent in resetEvents)
        {
            if (resetEffectFlags.TryAdd(singleResetEvent, [handlerEffectFlag]))
            {
                continue;
            }

            resetEffectFlags[singleResetEvent].Add(handlerEffectFlag);
        }

        return true;
    }

    public bool RegisterGlobalEffectFlag(GlobalEffectGroup globalEffectFlag, ResetInformation? resetInformation = null)
    {
        // Register the effect flag as 1, otherwise increment it if it has already been registered.
        if (!registeredGlobalFlags.TryAdd(globalEffectFlag, 1))
        {
            registeredGlobalFlags[globalEffectFlag] += 1;
        }

        // Set up the reset for this increment, if there is a reset value.
        if (resetInformation is null || resetInformation.ResetEvent <= 0)
        {
            return true;
        }

        // Add the countdown or reset the countdown.
        if (resetInformation.Countdown > 0 && !globalFlagResetCountdown.TryAdd(globalEffectFlag, resetInformation.Countdown))
        {
            globalFlagResetCountdown[globalEffectFlag] = resetInformation.Countdown;
        }

        // Set up the reset events for the global effect flag.
        var resetEvents = Enum.GetValues<ResetEvent>().Where(ev => (resetInformation.ResetEvent & ev) > 0);
        foreach (var singleResetEvent in resetEvents)
        {
            if (resetGlobalFlags.TryAdd(singleResetEvent, [globalEffectFlag]))
            {
                continue;
            }

            resetGlobalFlags[singleResetEvent].Add(globalEffectFlag);
        }

        return true;
    }

    public bool ResetEffectFlags(ResetEvent resetEvent)
    {
        var resetEvents = Enum.GetValues<ResetEvent>().Where(ev => (resetEvent & ev) > 0);
        var flagsWereReset = false;
        foreach (var singleResetEvent in resetEvents)
        {
            // Clone the sets.
            var instanceResets = resetEffectFlags.GetValueOrDefault(singleResetEvent, []).Where(ReduceResetEffectFlagCountdown);
            var globalResets = resetGlobalFlags.GetValueOrDefault(singleResetEvent, []).Where(ReduceResetGlobalFlagCountdown);
            if (!instanceResets.Any() && !globalResets.Any())
            {
                continue;
            }

            var successfulInstanceReset = instanceResets.Select(RemoveEffectFlag);
            var successfulGlobalReset = globalResets.Select(RemoveGlobalEffectGroup);
            flagsWereReset = successfulInstanceReset.Any(b => b) || successfulGlobalReset.Any(b => b);
        }

        return flagsWereReset;
    }

    public bool ResetEffectFlagsForHandlers(IEnumerable<AbilityHandler> flagHandlers, ResetEvent resetEvent)
    {
        var resetEvents = Enum.GetValues<ResetEvent>().Where(ev => (resetEvent & ev) > 0);
        var flagsWereReset = false;
        foreach (var singleResetEvent in resetEvents)
        {
            // Clone the sets.
            var instanceResets = resetEffectFlags.GetValueOrDefault(singleResetEvent, [])
                .Where(g => flagHandlers.Contains(g.AbilityHandler))
                .Where(ReduceResetEffectFlagCountdown);
            if (!instanceResets.Any())
            {
                continue;
            }

            var successfulInstanceReset = instanceResets.Select(RemoveEffectFlag);
            flagsWereReset = successfulInstanceReset.Any(b => b);
        }

        return flagsWereReset;
    }

    public bool ResetHandlerEffectGroup(HandlerEffectGroup group)
    {
        return ReduceResetEffectFlagCountdown(group);
    }

    private bool ReduceResetEffectFlagCountdown(HandlerEffectGroup flag)
    {
        var resetCountdown = effectFlagResetCountdown.GetValueOrDefault(flag, 0);
        if (resetCountdown <= 0)
        {
            return true;
        }

        effectFlagResetCountdown[flag] -= 1;
        return false;
    }

    private bool ReduceResetGlobalFlagCountdown(GlobalEffectGroup flag)
    {
        var resetCountdown = globalFlagResetCountdown.GetValueOrDefault(flag, 0);
        if (resetCountdown <= 0)
        {
            return true;
        }

        globalFlagResetCountdown[flag] -= 1;
        return false;
    }

    private bool RemoveEffectFlag(HandlerEffectGroup flag)
    {
        // Remove the effect flag entirely, and then remove all instances of the flag because
        // flags should not mismatch with their reset events, or it's indicative of a greater issue.
        // As such we are ignoring said complexity and zero-ing it out.
        if (!registeredEffectFlags.Remove(flag))
        {
            return false;
        }

        // Remove the flag's inclusion from any reset tracking.
        effectFlagResetCountdown.Remove(flag);
        foreach (var resetSet in resetEffectFlags.Values)
        {
            resetSet.Remove(flag);
        }

        return true;
    }

    private bool RemoveGlobalEffectGroup(GlobalEffectGroup flag)
    {
        // Remove the effect flag entirely, and then remove all instances of the flag because
        // flags should not mismatch with their reset events, or it's indicative of a greater issue.
        // As such we are ignoring said complexity and zero-ing it out.
        if (!registeredGlobalFlags.Remove(flag))
        {
            return false;
        }

        // Remove the flag's inclusion from any reset tracking.
        globalFlagResetCountdown.Remove(flag);
        foreach (var resetSet in resetGlobalFlags.Values)
        {
            resetSet.Remove(flag);
        }

        return true;
    }
}