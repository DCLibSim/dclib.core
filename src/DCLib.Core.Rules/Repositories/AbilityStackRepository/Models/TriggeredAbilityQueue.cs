namespace DCLib.Core.Rules.Repositories.AbilityStackRepository.Models;

using Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Models;

/// <summary>
/// Represents an ability that has been triggered into the stack.
/// </summary>
/// <param name="Ability">The ability that was triggered.</param>
/// <param name="EventProperties">The event that triggered the ability, saved for passing into the activation and operation conditions.</param>
internal sealed record TriggeredAbility(RegisteredAbility Ability, EventProperties EventProperties);
