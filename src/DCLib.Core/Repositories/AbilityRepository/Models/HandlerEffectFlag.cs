namespace DCLib.Core.Repositories.AbilityRepository.Models;

using Data.Types;

internal sealed record HandlerEffectFlag(HandlerEffectGroup HandlerEffectGroup, TriggerEvent ResetEvent);