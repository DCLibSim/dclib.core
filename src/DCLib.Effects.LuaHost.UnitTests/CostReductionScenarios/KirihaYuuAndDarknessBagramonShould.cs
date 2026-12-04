namespace DCLib.Effects.LuaHost.UnitTests.CostReductionScenarios;

using Xunit;
using static DarknessBagramonScenario;

/// <summary>
/// Developer scenarios (2026-12-02): Kiriha Aonuma (BT10-088) and Yuu Amano (BT10-093) are both on the field, with DarknessBagramon (EX10-059).
/// Memory is 0, so a cost of 10 can be paid and 11 cannot: the card needs a reduction of at least 6.
/// Kiriha reduces nothing: by suspending it, DigiXros may use cards from under the Tamers.
/// Yuu and Kiriha trigger in the interrupt step of Played, DigiXros in Playing (TRIGGER_PLAYING_RULE).
/// Every optional ability is refused by the player, so playing the card still proves the abilities it needed were mandatory.
/// <para>
/// Not covered yet because the scripts cannot be given the state: Kiriha already suspended (needs a way to suspend a character from a test),
/// and the flag that Kiriha leaves on the played card (see the extender design).
/// </para>
/// </summary>
public class KirihaYuuAndDarknessBagramonShould
{
    [Fact]
    public async Task NoPurpleUnderTamersAndNoBagramonOrDarkKnightmonAnywhere_PlayIsNotOffered()
    {
        // Developer: nothing under the Tamers, and no Bagramon/DarkKnightmon in hand, field or Tamers: not offered.
        var scenario = Create();
        scenario.AddYuu();
        scenario.AddKiriha();
        await scenario.StartAsync();

        Assert.False(await scenario.IsPlayOfferedAsync());
    }

    [Fact]
    public async Task BagramonAndDarkKnightmonUnderTamers_NoExtraPurple_KirihaAndDigiXrosAreMandatory()
    {
        // Developer: no extra purple under the Tamers, but Bagramon and DarkKnightmon are under a Tamer as digivolution cards.
        // DarknessBagramon can be played, Kiriha is mandatory, DigiXros is mandatory, and Yuu is offered but cannot be used at all.
        // 16 - 3 - 3 = 10. Yuu has no extra card to place, so it changes nothing.
        var scenario = Create();
        scenario.AddYuu();
        scenario.AddKiriha();
        scenario.PutBagramonUnder(Tamer.Yuu);
        scenario.PutDarkKnightmonUnder(Tamer.Yuu);
        await scenario.StartAsync();

        var result = await scenario.PlayAsync();

        Assert.True(result.Offered);
        Assert.True(result.Played);
        Assert.Equal(-10, result.MemoryAfterPlay);
    }

    [Theory]
    [InlineData(Tamer.Yuu)]
    [InlineData(Tamer.Kiriha)]
    public async Task BagramonAndDarkKnightmonUnderTheSameTamer_AnyTamerWorks(Tamer holder)
    {
        // Developer: "as any of the Tamers".
        var scenario = Create();
        scenario.AddYuu();
        scenario.AddKiriha();
        scenario.PutBagramonUnder(holder);
        scenario.PutDarkKnightmonUnder(holder);
        await scenario.StartAsync();

        var result = await scenario.PlayAsync();

        Assert.True(result.Played);
        Assert.Equal(-10, result.MemoryAfterPlay);
    }

    // ---- More scenarios from the same rules ----

    [Fact]
    public async Task BagramonAndDarkKnightmonSplitBetweenTheTwoTamers_PlayIsOffered()
    {
        var scenario = Create();
        scenario.AddYuu();
        scenario.AddKiriha();
        scenario.PutBagramonUnder(Tamer.Yuu);
        scenario.PutDarkKnightmonUnder(Tamer.Kiriha);
        await scenario.StartAsync();

        var result = await scenario.PlayAsync();

        Assert.True(result.Played);
        Assert.Equal(-10, result.MemoryAfterPlay);
    }

    [Fact]
    public async Task BagramonUnderATamerAndDarkKnightmonInHand_KirihaIsMandatory()
    {
        // Only one of the two DigiXros cards needs Kiriha, and DigiXros is still needed: 16 - 6 = 10.
        var scenario = Create();
        scenario.AddYuu();
        scenario.AddKiriha();
        scenario.PutBagramonUnder(Tamer.Yuu);
        scenario.PutDarkKnightmonInHand();
        await scenario.StartAsync();

        var result = await scenario.PlayAsync();

        Assert.True(result.Played);
        Assert.Equal(-10, result.MemoryAfterPlay);
    }

    [Fact]
    public async Task BagramonAndDarkKnightmonUnderATamerButNoKiriha_PlayIsNotOffered()
    {
        var scenario = Create();
        scenario.AddYuu();
        scenario.PutBagramonUnder(Tamer.Yuu);
        scenario.PutDarkKnightmonUnder(Tamer.Yuu);
        await scenario.StartAsync();

        Assert.False(await scenario.IsPlayOfferedAsync());
    }

    [Fact]
    public async Task KirihaWithNothingToUse_PlayIsNotOffered()
    {
        // Kiriha alone reduces nothing: it must not make the play look possible.
        var scenario = Create();
        scenario.AddKiriha();
        await scenario.StartAsync();

        Assert.False(await scenario.IsPlayOfferedAsync());
    }

    [Fact]
    public async Task OnlyBagramonUnderATamer_PlayIsNotOffered()
    {
        // DigiXros needs both cards, even with Kiriha.
        var scenario = Create();
        scenario.AddYuu();
        scenario.AddKiriha();
        scenario.PutBagramonUnder(Tamer.Yuu);
        await scenario.StartAsync();

        Assert.False(await scenario.IsPlayOfferedAsync());
    }

    [Fact]
    public async Task ThreeExtraPurpleAndBothDigiXrosCardsUnderTamers_PlayIsOffered_AndTheCostEndsAtTenOrLess()
    {
        // Yuu (-6 from 3 extra purple) and DigiXros through Kiriha (-6) are each enough and both together give -12.
        // Which of them is mandatory is up to the scripts, so any valid combination passes: 16 - 12 = 4 up to 16 - 6 = 10.
        var scenario = Create();
        scenario.AddYuu();
        scenario.AddKiriha();
        scenario.PutPurpleUnder(Tamer.Yuu, 3);
        scenario.PutBagramonUnder(Tamer.Kiriha);
        scenario.PutDarkKnightmonUnder(Tamer.Kiriha);
        await scenario.StartAsync();

        var result = await scenario.PlayAsync();

        Assert.True(result.Offered);
        Assert.True(result.Played);
        Assert.InRange(result.MemoryAfterPlay!.Value, -MaximumPayableCostAtMemoryZero, -4);
    }

    [Fact]
    public async Task ThreeExtraPurpleUnderTamersAndKirihaOnly_YuuAloneIsMandatory()
    {
        // Kiriha has nothing to extend, so only Yuu can pay: 16 - 6 = 10.
        var scenario = Create();
        scenario.AddYuu();
        scenario.AddKiriha();
        scenario.PutPurpleUnder(Tamer.Kiriha, 3);
        await scenario.StartAsync();

        var result = await scenario.PlayAsync();

        Assert.True(result.Played);
        Assert.Equal(-10, result.MemoryAfterPlay);
    }

    [Fact]
    public async Task MemoryThatCanAlreadyPayTheCost_KirihaIsOptional()
    {
        // Quick check: memory 10 can pay the full 16, so nothing is mandatory. The player refuses everything and is asked.
        var scenario = Create(memory: 10);
        scenario.AddYuu();
        scenario.AddKiriha();
        scenario.PutBagramonUnder(Tamer.Yuu);
        scenario.PutDarkKnightmonUnder(Tamer.Yuu);
        await scenario.StartAsync();

        var result = await scenario.PlayAsync();

        Assert.True(result.Played);
        Assert.Equal(-6, result.MemoryAfterPlay);
        Assert.True(scenario.YesNoQuestionsAsked > 0);
    }
}
