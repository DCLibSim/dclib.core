namespace DCLib.Core.Services.AbilityService.Models;

using DCLib.Core.Game;

/// <summary>
/// A list of all registered abilities to retrieve from.
/// </summary>
internal sealed class AbilitySet
{
    /// <summary>
    /// A list of continuous abilities to track each time an event occurs.
    /// </summary>
    public List<Ability> ContinuousAbilities { get; set; } = [];

    /// <summary>
    /// A list of triggered non-immediate abilities to retrieve from, when an event is called.
    /// </summary>
    public TriggeredAbilityList TriggeredAbilities { get; set; } = [];

    /// <summary>
    /// A list of immediate abilities to retrieve from, when an event is called.
    /// </summary>
    public TriggeredAbilityList ImmediateAbilities { get; set; } = [];
}
