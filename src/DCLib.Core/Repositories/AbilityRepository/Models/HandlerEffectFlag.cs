namespace DCLib.Core.Repositories.AbilityRepository.Models;

using DCLib.Core.Game.Types;

internal sealed record HandlerEffectFlag(HandlerEffectGroup HandlerEffectGroup, TriggerEvent ResetEvent);