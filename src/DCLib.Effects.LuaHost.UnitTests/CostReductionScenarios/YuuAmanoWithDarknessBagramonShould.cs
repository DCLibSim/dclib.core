namespace DCLib.Effects.LuaHost.UnitTests.CostReductionScenarios;

using Xunit;
using static DarknessBagramonScenario;

/// <summary>
/// Developer scenarios (2026-12-02): Yuu Amano (BT10-093) with DarknessBagramon (EX10-059, cost 16, [DigiXros -3] [Bagramon] x [DarkKnightmon]).
/// Memory is 0, so a cost of 10 can be paid and 11 cannot: the card needs a reduction of at least 6.
/// Yuu reduces 2 for each of up to 3 purple Digimon placed from under the Tamers (Bagramon and DarkKnightmon are not "extra" cards for Yuu).
/// DigiXros reduces 3 for each of Bagramon and DarkKnightmon placed from the hand or the field.
/// Every optional ability is refused by the player, so playing the card still proves the abilities it needed were mandatory.
/// </summary>
public class YuuAmanoWithDarknessBagramonShould
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public async Task FewerThanThreePurpleUnderYuuAndNoBagramon_PlayIsNotOffered(int purpleUnderYuu)
    {
        // Developer: without 3 purple Digimon under Yuu and with no Bagramon/DarkKnightmon in hand or field, it cannot be offered (at most -4).
        var scenario = Create();
        scenario.AddYuu();
        scenario.PutPurpleUnder(Tamer.Yuu, purpleUnderYuu);
        await scenario.StartAsync();

        Assert.False(await scenario.IsPlayOfferedAsync());
    }

    [Fact]
    public async Task TwoPurpleUnderYuuAndBagramonInHand_PlayIsOffered_AndEveryReductionIsMandatory()
    {
        // Developer: 2 purple under Yuu (-4) and Bagramon in hand (-3) can be offered, and all the reductions are mandatory.
        // 16 - 4 - 3 = 9 can be paid, and leaving either reduction out cannot (12 or 13).
        var scenario = Create();
        scenario.AddYuu();
        scenario.PutPurpleUnder(Tamer.Yuu, 2);
        scenario.PutBagramonInHand();
        await scenario.StartAsync();

        var result = await scenario.PlayAsync();

        Assert.True(result.Offered);
        Assert.True(result.Played);
        Assert.Equal(-9, result.MemoryAfterPlay);
        Assert.Equal(0, scenario.YesNoQuestionsAsked);
    }

    [Fact]
    public async Task ThreePurpleUnderYuuAndBothInHand_PlayIsOffered_AndTheCostEndsAtTenOrLess()
    {
        // Developer: 3 purple under Yuu (-6), Bagramon and DarkKnightmon in hand (-6): offered, and it is mandatory to reduce to 10 or less in some
        // combination. Yuu alone (-6) and DigiXros alone (-6) are each enough, so which ability is mandatory is up to the scripts
        // (activation conditions, mandatory_when or another ability). The range accepts any valid combination: 4 (both) to 10 (one of them).
        var scenario = Create();
        scenario.AddYuu();
        scenario.PutPurpleUnder(Tamer.Yuu, 3);
        scenario.PutBagramonInHand();
        scenario.PutDarkKnightmonInHand();
        await scenario.StartAsync();

        var result = await scenario.PlayAsync();

        Assert.True(result.Offered);
        Assert.True(result.Played);
        Assert.InRange(result.MemoryAfterPlay!.Value, -MaximumPayableCostAtMemoryZero, -4);
    }

    // ---- More scenarios from the same rules ----

    [Fact]
    public async Task ThreePurpleUnderYuuAndNothingElse_PlayIsOffered_AndYuuIsMandatory()
    {
        // Yuu alone is exactly enough: 16 - 6 = 10.
        var scenario = Create();
        scenario.AddYuu();
        scenario.PutPurpleUnder(Tamer.Yuu, 3);
        await scenario.StartAsync();

        var result = await scenario.PlayAsync();

        Assert.True(result.Played);
        Assert.Equal(-10, result.MemoryAfterPlay);
        Assert.Equal(0, scenario.YesNoQuestionsAsked);
    }

    [Fact]
    public async Task BagramonAndDarkKnightmonInHandAndNoYuu_PlayIsOffered_AndDigiXrosIsMandatory()
    {
        // DigiXros alone is exactly enough: 16 - 3 - 3 = 10.
        var scenario = Create();
        scenario.PutBagramonInHand();
        scenario.PutDarkKnightmonInHand();
        await scenario.StartAsync();

        var result = await scenario.PlayAsync();

        Assert.True(result.Played);
        Assert.Equal(-10, result.MemoryAfterPlay);
        Assert.Equal(0, scenario.YesNoQuestionsAsked);
    }

    [Fact]
    public async Task OnlyBagramonInHandAndNoYuu_PlayIsNotOffered()
    {
        // DigiXros needs both cards. Bagramon alone gives nothing, so the cost stays 16.
        var scenario = Create();
        scenario.PutBagramonInHand();
        await scenario.StartAsync();

        Assert.False(await scenario.IsPlayOfferedAsync());
    }

    [Fact]
    public async Task BagramonAndDarkKnightmonOnlyUnderYuuWithoutKiriha_PlayIsNotOffered()
    {
        // Without Kiriha, DigiXros cannot use cards from under Tamers, and they are not "extra" cards for Yuu either.
        var scenario = Create();
        scenario.AddYuu();
        scenario.PutBagramonUnder(Tamer.Yuu);
        scenario.PutDarkKnightmonUnder(Tamer.Yuu);
        await scenario.StartAsync();

        Assert.False(await scenario.IsPlayOfferedAsync());
    }

    [Fact]
    public async Task MemoryThatCanAlreadyPayTheCost_EveryReductionIsOptional()
    {
        // Quick check: if the memory can already pay (memory 10: 16 leaves -6), nothing is mandatory.
        // The player refuses everything and pays the full cost, and is asked about each optional ability.
        var scenario = Create(memory: 10);
        scenario.AddYuu();
        scenario.PutPurpleUnder(Tamer.Yuu, 3);
        scenario.PutBagramonInHand();
        scenario.PutDarkKnightmonInHand();
        await scenario.StartAsync();

        var result = await scenario.PlayAsync();

        Assert.True(result.Played);
        Assert.Equal(-6, result.MemoryAfterPlay);
        Assert.True(scenario.YesNoQuestionsAsked > 0);
    }

    [Fact]
    public async Task MemoryThatCanAlreadyPayTheCost_PlayerAcceptsEverything_PaysTheReducedCost()
    {
        var scenario = Create(memory: 10);
        scenario.AddYuu();
        scenario.PutPurpleUnder(Tamer.Yuu, 3);
        scenario.PutBagramonInHand();
        scenario.PutDarkKnightmonInHand();
        scenario.AnswerToOptionalAbilities = true;
        await scenario.StartAsync();

        var result = await scenario.PlayAsync();

        // Both abilities are used: 16 - 6 - 6 = 4, so memory 10 ends at 6.
        Assert.Equal(6, result.MemoryAfterPlay);
    }
}
