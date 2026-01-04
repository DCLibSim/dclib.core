namespace DCLib.Core.Repositories.AbilityRepository.Models;

using Data.Types;
using Game.Models;


/// <summary>
/// A global group to assign a flag or count limit to, used as a key. 
/// </summary>
/// <param name="SetId">The card's unique identifier to attach it to.</param>
/// <param name="Group">Which group of the <paramref name="SetId"/> to track against.</param>
internal sealed record GlobalEffectGroup(string SetId, uint Group);

internal sealed record HandlerEffectGroup(AbilityHandler AbilityHandler, uint Group);

internal sealed record HandlerEffectFlag(HandlerEffectGroup HandlerEffectGroup, TriggerEvent ResetEvent);

internal sealed record GlobalEffectFlag(GlobalEffectGroup GlobalEffectGroup, TriggerEvent ResetEvent);