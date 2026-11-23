#if PLAY_STEPS
namespace DCLib.Core.Rules.UnitTests.Services;

using AbilityStateServices.AbilityStep;
using Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;

public class AbilityStepServiceShould
{
    private static AbilityStep PlayStep(GameCardId card) => AbilityStep.ForPlay([card], new Player(0));

    [Fact]
    public void ReturnStepsInTheOrderTheyWereAdded()
    {
        // Requirement: steps are stored per ability and kept in recorded order.
        var service = new AbilityStepService();
        var owner = new AbilityId();
        var first = PlayStep(new GameCardId());
        var second = PlayStep(new GameCardId());

        service.AddStep(owner, first);
        service.AddStep(owner, second);

        Assert.Equal(new[] { first, second }, service.TakeSteps(owner));
    }

    [Fact]
    public void RemoveStepsWhenTaken()
    {
        // Requirement: taking steps empties them, so a step cannot be executed twice.
        var service = new AbilityStepService();
        var owner = new AbilityId();
        service.AddStep(owner, PlayStep(new GameCardId()));

        service.TakeSteps(owner);

        Assert.Empty(service.TakeSteps(owner));
    }

    [Fact]
    public void ReturnNoStepsForAnAbilityWithNone()
    {
        var service = new AbilityStepService();

        Assert.Empty(service.TakeSteps(new AbilityId()));
    }

    [Fact]
    public void ClearDiscardOnlyTheGivenAbilitiesSteps()
    {
        // Requirement: clearing (the end-of-activation flush) discards without executing, per ability.
        var service = new AbilityStepService();
        var cleared = new AbilityId();
        var kept = new AbilityId();
        var keptStep = PlayStep(new GameCardId());
        service.AddStep(cleared, PlayStep(new GameCardId()));
        service.AddStep(kept, keptStep);

        service.Clear(cleared);

        Assert.Empty(service.TakeSteps(cleared));
        Assert.Equal(new[] { keptStep }, service.TakeSteps(kept));
    }
}

#endif
