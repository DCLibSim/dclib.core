namespace DCLib.Core.Repositories.AbilityRepository.Models;

using Data.Types;
using DCLib.Core.Game.Types;

internal sealed record GlobalEffectFlag(GlobalEffectGroup GlobalEffectGroup, TriggerEvent ResetEvent);