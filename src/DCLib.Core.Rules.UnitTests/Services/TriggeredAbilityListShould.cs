namespace DCLib.Core.Rules.UnitTests.Services;

using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;
using DCLib.Core.Rules.Repositories.AbilityRepository.Models;

/// <summary>
/// Direct tests for <see cref="TriggeredAbilityList"/>: the per-event index behind triggered abilities, immediate abilities and event hooks.
/// </summary>
/// <remarks>
/// Developer requirements (agreed 2026-11-13):
/// <list type="bullet">
/// <item><description>An ability with no event is never tracked.</description></item>
/// <item><description>Every tracked ability, built-in or custom, is visible through enumeration, <c>Count</c> and <c>Contains</c>.</description></item>
/// <item><description>A trigger event is one plain id (agreed 2026-11-19, replacing flags). A built-in event and a custom event
/// (<c>&gt;= TriggerEvent.Custom</c>) are both one key, and nothing is ever split into several events.</description></item>
/// <item><description>A value that is neither a built-in event nor at or above <c>TriggerEvent.Custom</c> (for example two built-in events combined
/// the old flag way) is rejected when it is added, because it would otherwise be tracked under an id that nothing raises.</description></item>
/// <item><description>Removing an ability removes it from every index it was in, and removing one that was never added does not throw.</description></item>
/// </list>
/// ASSUMED (not verified): <see cref="RegisteredAbility"/> has a public parameterless constructor (it does) and a settable <c>Event</c>.
/// </remarks>
public sealed class TriggeredAbilityListShould
{
    private const uint Custom = (uint)TriggerEvent.Custom;

    private static readonly TriggerEvent CustomA = (TriggerEvent)(Custom + 1);
    private static readonly TriggerEvent CustomB = (TriggerEvent)(Custom + 2);

    [Fact]
    public void IgnoreAnAbilityWithNoEvent()
    {
        var list = new TriggeredAbilityList();
        var ability = NewAbility(TriggerEvent.None);

        list.Add(ability);

        Assert.Empty(list);
        Assert.Equal(0, list.Count);
        Assert.False(list.Contains(ability));
    }

    [Fact]
    public void TrackABuiltInAbilityInTheSetAndUnderItsEvent()
    {
        var list = new TriggeredAbilityList();
        var ability = NewAbility(TriggerEvent.Played);

        list.Add(ability);

        Assert.Equal(1, list.Count);
        Assert.True(list.Contains(ability));
        Assert.Contains(ability, list);
        Assert.Contains(ability, list[TriggerEvent.Played]);
    }

    [Fact]
    public void TrackACustomAbilityInTheSetAndUnderItsEvent()
    {
        // Regression: custom abilities were once indexed by event but never added to the full set, so lookups by
        // ability id and by handler could not see them.
        var list = new TriggeredAbilityList();
        var ability = NewAbility(CustomA);

        list.Add(ability);

        Assert.Equal(1, list.Count);
        Assert.True(list.Contains(ability));
        Assert.Contains(ability, list);
        Assert.Contains(ability, list[CustomA]);
    }

    [Fact]
    public void RejectACombinationOfBuiltInEvents()
    {
        // Requirement: an ability has exactly one event. Two built-in events combined with | is not an event, and the list says so
        // instead of tracking the ability under an id that nothing will ever raise.
        var list = new TriggeredAbilityList();
        var combined = (TriggerEvent)((uint)TriggerEvent.Played | (uint)TriggerEvent.Digivolved);
        var ability = NewAbility(combined);

        Assert.Throws<ArgumentOutOfRangeException>(() => list.Add(ability));

        Assert.Equal(0, list.Count);
        Assert.False(list.Contains(ability));
        Assert.Empty(list[TriggerEvent.Played]);
        Assert.Empty(list[TriggerEvent.Digivolved]);
    }

    [Fact]
    public void RejectAValueJustBelowTheCustomRange()
    {
        // Requirement: the custom range starts exactly at TriggerEvent.Custom. The value below it is not a built-in event either.
        var list = new TriggeredAbilityList();

        Assert.Throws<ArgumentOutOfRangeException>(() => list.Add(NewAbility((TriggerEvent)(Custom - 1))));
        Assert.Equal(0, list.Count);
    }

    [Fact]
    public void AcceptTheFirstCustomEvent()
    {
        var list = new TriggeredAbilityList();
        var ability = NewAbility(TriggerEvent.Custom);

        list.Add(ability);

        Assert.Contains(ability, list[TriggerEvent.Custom]);
    }

    [Fact]
    public void KeepEachBuiltInEventSeparate()
    {
        var list = new TriggeredAbilityList();
        var played = NewAbility(TriggerEvent.Played);
        var digivolved = NewAbility(TriggerEvent.Digivolved);

        list.Add(played);
        list.Add(digivolved);

        Assert.Equal([played], list[TriggerEvent.Played]);
        Assert.Equal([digivolved], list[TriggerEvent.Digivolved]);
        Assert.Empty(list[TriggerEvent.Deleted]);
        Assert.Equal(2, list.Count);
    }

    [Fact]
    public void KeepACustomEventWhoseValueContainsBuiltInBitsAsOneEvent()
    {
        // Regression guard from the flag days: Custom + 5 has the Played and Deleted bits set (1 | 4), but it is one custom id.
        var list = new TriggeredAbilityList();
        var withLowBits = (TriggerEvent)(Custom + 5);
        var ability = NewAbility(withLowBits);

        list.Add(ability);

        Assert.Contains(ability, list[withLowBits]);
        Assert.DoesNotContain(ability, list[TriggerEvent.Played]);
        Assert.DoesNotContain(ability, list[TriggerEvent.Deleted]);
        Assert.DoesNotContain(ability, list[TriggerEvent.Custom]);
    }

    [Fact]
    public void KeepDifferentCustomEventsSeparate()
    {
        var list = new TriggeredAbilityList();
        var first = NewAbility(CustomA);
        var second = NewAbility(CustomB);

        list.Add(first);
        list.Add(second);

        Assert.Equal([first], list[CustomA]);
        Assert.Equal([second], list[CustomB]);
        Assert.Equal(2, list.Count);
    }

    [Fact]
    public void KeepEveryAbilityRegisteredUnderTheSameCustomEvent()
    {
        var list = new TriggeredAbilityList();
        var first = NewAbility(CustomA);
        var second = NewAbility(CustomA);

        list.Add(first);
        list.Add(second);

        Assert.Equal(2, list[CustomA].Count());
        Assert.Contains(first, list[CustomA]);
        Assert.Contains(second, list[CustomA]);
    }

    [Fact]
    public void ReturnNothingForAnEventNoAbilityUses()
    {
        var list = new TriggeredAbilityList();

        Assert.Empty(list[CustomA]);
        Assert.Empty(list[TriggerEvent.Played]);
    }

    [Fact]
    public void ReturnNothingForACustomEventAfterItsAbilitiesAreRemoved()
    {
        var list = new TriggeredAbilityList();
        list.Add(NewAbility(CustomA));
        list.Clear();

        Assert.Empty(list[CustomA]);
    }

    [Fact]
    public void RemoveACustomAbilityFromTheSetAndItsEvent()
    {
        // Regression guard: a removed custom ability must not keep triggering.
        var list = new TriggeredAbilityList();
        var ability = NewAbility(CustomA);
        list.Add(ability);

        var removed = list.Remove(ability);

        Assert.True(removed);
        Assert.False(list.Contains(ability));
        Assert.Empty(list[CustomA]);
        Assert.Equal(0, list.Count);
    }

    [Fact]
    public void RemoveACustomAbilityWithoutTouchingAnotherUnderTheSameEvent()
    {
        var list = new TriggeredAbilityList();
        var kept = NewAbility(CustomA);
        var removedAbility = NewAbility(CustomA);
        list.Add(kept);
        list.Add(removedAbility);

        list.Remove(removedAbility);

        Assert.Equal([kept], list[CustomA]);
        Assert.Equal(1, list.Count);
    }

    [Fact]
    public void RemoveABuiltInAbilityFromItsEvent()
    {
        var list = new TriggeredAbilityList();
        var ability = NewAbility(TriggerEvent.Played);
        list.Add(ability);

        var removed = list.Remove(ability);

        Assert.True(removed);
        Assert.Empty(list[TriggerEvent.Played]);
        Assert.Equal(0, list.Count);
    }

    [Fact]
    public void ReportNothingRemovedForAnInvalidEventThatWasNeverAdded()
    {
        // Removing never throws, even for a value that Add would have rejected.
        var list = new TriggeredAbilityList();
        var combined = (TriggerEvent)((uint)TriggerEvent.Played | (uint)TriggerEvent.Digivolved);

        Assert.False(list.Remove(NewAbility(combined)));
    }

    [Fact]
    public void ReportNothingRemovedForACustomAbilityThatWasNeverAdded()
    {
        // Removing an unknown custom ability is not an error. (Fails today if RemoveFromList indexes the dictionary directly.)
        var list = new TriggeredAbilityList();

        var removed = list.Remove(NewAbility(CustomA));

        Assert.False(removed);
    }

    [Fact]
    public void ReportNothingRemovedForAnAbilityWithNoEvent()
    {
        var list = new TriggeredAbilityList();

        Assert.False(list.Remove(NewAbility(TriggerEvent.None)));
    }

    [Fact]
    public void ClearTheSetAndEveryEventIncludingCustomOnes()
    {
        var list = new TriggeredAbilityList();
        list.Add(NewAbility(TriggerEvent.Played));
        list.Add(NewAbility(CustomA));

        list.Clear();

        Assert.Empty(list);
        Assert.Empty(list[TriggerEvent.Played]);
        Assert.Empty(list[CustomA]);
    }

    [Fact]
    public void CopyEveryTrackedAbilityIncludingCustomOnes()
    {
        var list = new TriggeredAbilityList();
        var builtIn = NewAbility(TriggerEvent.Played);
        var custom = NewAbility(CustomA);
        list.Add(builtIn);
        list.Add(custom);

        var copy = new RegisteredAbility[2];
        list.CopyTo(copy, 0);

        Assert.Contains(builtIn, copy);
        Assert.Contains(custom, copy);
    }

    private static RegisteredAbility NewAbility(TriggerEvent trigger) => new()
    {
        Event = trigger,
        AbilityIdentifier = new AbilityId(),
        OriginalSource = new GameCardId(),
        Source = new AbilityHandler()
    };
}