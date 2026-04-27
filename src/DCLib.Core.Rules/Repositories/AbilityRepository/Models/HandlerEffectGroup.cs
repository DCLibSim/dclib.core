namespace DCLib.Core.Rules.Repositories.AbilityRepository.Models;

using Abstractions.Services.AbilityService.Models;

internal sealed record HandlerEffectGroup(AbilityHandler AbilityHandler, uint Group);