namespace DCLib.Core.Rules.Abstractions.Types;
/// <summary>
/// The activation limit for the ability.
/// </summary>
/// <param name="Count">How many times the ability can be activated before reaching its limit.</param>
/// <param name="Group">The activation count group to check against.</param>
/// <param name="ResetType">When the activation limit resets, by default it is <see cref="AbilityCountResetType.Turn"/>.</param>
/// <param name="SetId">The set id to track for the global effect group.</param>
public sealed record ActivationCountLimit(uint Count, uint Group, AbilityCountResetType ResetType, string? SetId);