namespace DCLib.Core.Repositories.AbilityRepository.Models;

using DCLib.Core.Game.Types;

internal sealed record GlobalEffectFlag(GlobalEffectGroup GlobalEffectGroup, TriggerEvent ResetEvent);