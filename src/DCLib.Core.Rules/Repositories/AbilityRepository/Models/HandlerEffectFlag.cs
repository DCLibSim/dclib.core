namespace DCLib.Core.Rules.Repositories.AbilityRepository.Models;

using Abstractions.Types;

internal sealed record HandlerEffectFlag(HandlerEffectGroup HandlerEffectGroup, TriggerEvent ResetEvent);