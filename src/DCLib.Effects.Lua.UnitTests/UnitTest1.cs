namespace DCLib.Effects.Lua.UnitTests;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// The two shipped scripts, loaded exactly as the runtime would load them:
/// Scripts/initialise.lua (shared) and Scripts/example-dp-buff.lua (card EX1-001).
/// Scenario: EX1-001 reads "[Continuous] This Digimon gets +1000 DP."
/// </summary>
public sealed class DpBuffScriptTests : LuaRuntimeTestBase
{
    private const string CardNumber = "EX1-001";

    private static readonly GameCardId Card = new();

    private async Task<Ability> RegisterDpBuffAsync()
    {
        await LoadScriptsAsync(ReadScript("example-dp-buff.lua"));
        Assert.True(await RegisterCardAsync(Card, CardNumber));
        return Abilities.SingleRegistered();
    }

    [Fact]
    public async Task DpBuffScript_RegistersExactlyOneAbility_OnTheCardInstance()
    {
        var ability = await RegisterDpBuffAsync();

        Assert.Single(Abilities.Registered);
        Assert.Equal((AbilityHandler)Card, Abilities.HandlerOf(ability.AbilityIdentifier));
        Assert.Equal(Card, ability.OriginalSource);
    }

    [Fact]
    public async Task DpBuffScript_IsAContinuousUpdateDpAbility_PrintedOnTheCharacter()
    {
        var ability = await RegisterDpBuffAsync();

        Assert.Equal(AbilityType.Continuous, ability.AbilityType);
        Assert.Equal(AbilityTypeModifier.Character, ability.AbilityTypeModifier);
        Assert.Equal(Location.BattleArea, ability.Location);
        Assert.Equal(AppliedEffect.UpdateDp, ability.Effect);
    }

    [Fact]
    public async Task DpBuffScript_HasNoTarget_SoTheEngineDefaultTargetsTheHandler()
    {
        var ability = await RegisterDpBuffAsync();

        Assert.Null(ability.Target);
    }

    [Fact]
    public async Task DpBuffScript_Adds1000Dp_ForAnyTarget()
    {
        var ability = await RegisterDpBuffAsync();

        var forCard = ability.Value!(ability.AbilityIdentifier, Card, null, null, null, Reason.None);
        var forCharacter = ability.Value!(ability.AbilityIdentifier, null, new GameCharacterId(), null, null, Reason.None);

        Assert.Equal(1000, forCard);
        Assert.Equal(1000, forCharacter);
    }

    [Fact]
    public async Task CardWithoutAScript_RegistersNothing()
    {
        await LoadScriptsAsync(ReadScript("example-dp-buff.lua"));

        var registered = await RegisterCardAsync(new GameCardId(), "NO-SCRIPT");

        Assert.False(registered);
        Assert.Empty(Abilities.Registered);
    }

    [Fact]
    public async Task LoadingScripts_RegistersNothing_UntilACardInstanceIsRegistered()
    {
        await LoadScriptsAsync(ReadScript("example-dp-buff.lua"));

        Assert.Empty(Abilities.Registered);
    }
}