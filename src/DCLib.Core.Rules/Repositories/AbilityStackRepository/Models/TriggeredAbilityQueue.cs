namespace DCLib.Core.Rules.Repositories.AbilityStackRepository.Models;

using Abstractions.Models;
using Abstractions.Services.AbilityService.Models;

internal sealed record TriggeredAbility(Ability Ability, EventProperties EventProperties);
