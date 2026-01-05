namespace DCLib.Core.Repositories.AbilityRepository.Models;

using Services.AbilityService.Models;

internal sealed record HandlerEffectGroup(AbilityHandler AbilityHandler, uint Group);