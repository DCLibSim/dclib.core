namespace DCLib.Core.Rules.Repositories.EffectFlagRepository.Models;

using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;

internal sealed record HandlerEffectGroup(AbilityHandler AbilityHandler, uint Group);