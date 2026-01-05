namespace DCLib.Core.Repositories.AbilityRepository.Models;

using Data.Types;

internal sealed record GlobalEffectFlag(GlobalEffectGroup GlobalEffectGroup, TriggerEvent ResetEvent);