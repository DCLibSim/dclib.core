namespace DCLib.Core.Rules.UnitTests.Services;

using DCLib.Core.Rules.AbilityStateServices.Reset;
using DCLib.Core.Rules.Abstractions.Services.AbilityService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.UnitTests.EndToEndHandlerTests.Mocking;

/// <summary>
/// The public effect flag API on <see cref="IAbilityService"/>: the state an Event Hook records for other abilities to read.
/// </summary>
/// <remarks>
/// Requirements (agreed 2026-11-22): a flag is registered on a handler (a card, a character or a player) in a group, and reads as a count of
/// registrations. Different handlers and groups are separate flags. A flag registered with a reset event is cleared by that event, and one
/// registered without is never cleared.
/// </remarks>
public sealed class EffectFlagsShould
{
    private const uint Deleted = 1;
    private const uint Other = 2;

    [Fact]
    public void ReadAsZeroUntilRegistered()
    {
        var abilityService = NewDuel().GetRequiredService<IAbilityService>();

        Assert.Equal(0, abilityService.GetEffectFlag(new Player(0), Deleted));
    }

    [Fact]
    public void CountEachRegistration()
    {
        var abilityService = NewDuel().GetRequiredService<IAbilityService>();

        abilityService.RegisterEffectFlag(new Player(0), Deleted);
        abilityService.RegisterEffectFlag(new Player(0), Deleted);

        Assert.Equal(2, abilityService.GetEffectFlag(new Player(0), Deleted));
    }

    [Fact]
    public void KeepFlagsOnOtherHandlersAndGroupsSeparate()
    {
        var abilityService = NewDuel().GetRequiredService<IAbilityService>();

        abilityService.RegisterEffectFlag(new Player(0), Deleted);

        Assert.Equal(0, abilityService.GetEffectFlag(new Player(1), Deleted));
        Assert.Equal(0, abilityService.GetEffectFlag(new Player(0), Other));
    }

    [Fact]
    public void ClearAFlagOnItsResetEvent_AndKeepOneWithoutAReset()
    {
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        abilityService.RegisterEffectFlag(new Player(0), Deleted, ResetEvent.TurnEnd);
        abilityService.RegisterEffectFlag(new Player(0), Other);

        setup.GetRequiredService<IResetService>().ResetAllForEvent(ResetEvent.TurnEnd);

        Assert.Equal(0, abilityService.GetEffectFlag(new Player(0), Deleted));
        Assert.Equal(1, abilityService.GetEffectFlag(new Player(0), Other));
    }

    [Fact]
    public void NotClearAFlagOnADifferentResetEvent()
    {
        var setup = NewDuel();
        var abilityService = setup.GetRequiredService<IAbilityService>();
        abilityService.RegisterEffectFlag(new Player(0), Deleted, ResetEvent.TurnEnd);

        setup.GetRequiredService<IResetService>().ResetAllForEvent(ResetEvent.BattleEnd);

        Assert.Equal(1, abilityService.GetEffectFlag(new Player(0), Deleted));
    }

    private static PuzzleHandlerMockCreation NewDuel()
    {
        var setup = PuzzleHandlerMockCreation.Create();
        setup.PuzzleHandler.InitializeDuelPuzzle();
        return setup;
    }
}
