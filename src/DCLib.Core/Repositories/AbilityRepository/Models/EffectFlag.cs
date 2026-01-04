namespace DCLib.Core.Repositories.AbilityRepository.Models;

using Data.Types;
using Game.Models;

internal sealed record HandlerEffectGroup(AbilityHandler AbilityHandler, uint Group);

internal sealed record HandlerEffectFlag(HandlerEffectGroup HandlerEffectGroup, TriggerEvent ResetEvent);

internal sealed record GlobalEffectFlag(GlobalEffectGroup GlobalEffectGroup, TriggerEvent ResetEvent);