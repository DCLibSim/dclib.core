namespace DCLib.Effects.Lua;

using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Services.AbilityService;
using Core.Rules.Abstractions.Services.CardService;
using Core.Rules.Abstractions.Types;

/// <summary>
/// Loads and registers Lua-based effects for cards.
/// </summary>
public sealed class LuaEffectLoader
{
    private readonly IAbilityService abilityService;

    public LuaEffectLoader(ICardService _, IAbilityService abilityService)
    {
        this.abilityService = abilityService;
    }

    /// <summary>
    /// Registers initial effects for a card based on its set identifier.
    /// </summary>
    public void RegisterInitialEffect(string setIdentifier, GameCardId gameCardId)
    {
        if (setIdentifier is "BT1-029")
        {
            // Create an ability
            var abilityId = abilityService.CreateAbility(gameCardId);
            
            // Set properties one at a time, like Lua would do
            abilityService.SetAbilityType(abilityId, AbilityType.Triggered);
            abilityService.SetEvent(abilityId, TriggerEvent.Played);
            abilityService.SetOperation(abilityId, DrawCardOperation);
            abilityService.SetDescription(abilityId, new StringIdentifier(setIdentifier, 0));
            
            // Finally, register the ability
            abilityService.RegisterAbility(abilityId, gameCardId);
        }
    }

    /// <summary>
    /// A test operation that draws one card for the player activating the ability.
    /// </summary>
    private static void DrawCardOperation(
        AbilityId ability,
        Player user,
        IEnumerable<GameCardId> targetCards,
        IEnumerable<GameCharacterId> targetCharacters,
        Player? targetPlayer,
        AbilityId? reasonAbility,
        Player? reasonPlayer)
    {
        // For now, just log that the effect was triggered
        // The actual draw will be handled by the game state service
        var message = "[Effect] Gabumon's on-play ability was triggered!";
        System.Console.WriteLine(message);
    }
}