namespace DCLib.Effects.Lua;

using Core.Rules.Abstractions.Models;
using Core.Rules.Abstractions.Types;
using DCLib.Core.Rules;

/// <summary>
/// Loads and registers Lua-based effects for cards.
/// </summary>
public sealed class LuaEffectLoader
{
    public LuaEffectLoader()
    {
    }

    /// <summary>
    /// Registers initial effects for a card based on its set identifier.
    /// </summary>
    public void RegisterInitialEffect(string setIdentifier, GameCardId gameCardId)
    {
        // if (setIdentifier is "BT1-029")
        // {
        //     // Create an ability
        //     var abilityId = puzzleHandler.CreateAbility(gameCardId);
        //     
        //     // Set properties one at a time, like Lua would do
        //     puzzleHandler.SetAbilityType(abilityId, AbilityType.Triggered);
        //     puzzleHandler.SetEvent(abilityId, TriggerEvent.Played);
        //     puzzleHandler.SetOperation(abilityId, DrawCardOperation);
        //     puzzleHandler.SetDescription(abilityId, new StringIdentifier(setIdentifier, 0));
        //     
        //     // Finally, register the ability
        //     puzzleHandler.RegisterAbility(abilityId, gameCardId);
        // }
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