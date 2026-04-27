namespace DCLib.Core.Rules.Repositories.AbilityRepository.Models;

using Abstractions.Types;

internal sealed record GlobalEffectFlag(GlobalEffectGroup GlobalEffectGroup, TriggerEvent ResetEvent);