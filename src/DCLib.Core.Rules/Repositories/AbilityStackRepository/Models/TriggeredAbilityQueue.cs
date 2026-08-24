namespace DCLib.Core.Rules.Repositories.AbilityStackRepository.Models;

using Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Models;

internal sealed record TriggeredAbility(RegisteredAbility Ability, EventProperties EventProperties);
