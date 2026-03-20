namespace DCLib.Core.Repositories.AbilityStackRepository.Models;

using DCLib.Core.Services.AbilityService.Models;
using Game.Models;

internal sealed record TriggeredAbility(Ability Ability, EventProperties EventProperties);
