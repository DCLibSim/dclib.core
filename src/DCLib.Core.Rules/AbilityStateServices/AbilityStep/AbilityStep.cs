namespace DCLib.Core.Rules.AbilityStateServices.AbilityStep;

using Abstractions.Models;
using Abstractions.Types;

/// <summary>
/// The kind of action an <see cref="AbilityStep"/> will perform when it is executed.
/// </summary>
internal enum AbilityStepKind
{
    /// <summary>The step plays cards onto a player's field.</summary>
    Play,

    /// <summary>The step performs a procedure ability (digivolve, link, use, ...).</summary>
    Procedure,
}

/// <summary>
/// The stored parameters of a play or procedure that an ability asked to defer.
/// Steps are only data: recording one validates nothing, pays nothing and triggers nothing.
/// Executing the recorded steps later merges them into as few events as possible.
/// </summary>
/// <param name="Kind">Whether this step plays cards or performs a procedure.</param>
/// <param name="TargetCards">The cards the action is performed with.</param>
/// <param name="TargetCharacters">The characters the action is performed on.</param>
/// <param name="OverrideCost">If given, this memory cost replaces the cost the action calculates for itself.</param>
/// <param name="ProcedureAbility">For <see cref="AbilityStepKind.Procedure"/> steps, the procedure ability to perform.</param>
/// <param name="PlayToField">For <see cref="AbilityStepKind.Play"/> steps, the player whose field the cards are played to.</param>
/// <param name="PlayLocation">For <see cref="AbilityStepKind.Play"/> steps, the location the characters are created in, or the default if <c>null</c>.</param>
internal sealed record AbilityStep(
    AbilityStepKind Kind,
    IReadOnlyList<GameCardId> TargetCards,
    IReadOnlyList<GameCharacterId> TargetCharacters,
    int? OverrideCost = null,
    AbilityId? ProcedureAbility = null,
    Player? PlayToField = null,
    Location? PlayLocation = null)
{
    /// <summary>
    /// Creates a step that performs <paramref name="procedureAbility"/> against the given targets.
    /// </summary>
    public static AbilityStep ForProcedure(
        AbilityId procedureAbility,
        IEnumerable<GameCardId> targetCards,
        IEnumerable<GameCharacterId> targetCharacters,
        int? overrideCost = null) =>
        new(AbilityStepKind.Procedure, [.. targetCards], [.. targetCharacters], overrideCost, ProcedureAbility: procedureAbility);

    /// <summary>
    /// Creates a step that plays <paramref name="cards"/> to <paramref name="playToField"/>.
    /// </summary>
    public static AbilityStep ForPlay(
        IEnumerable<GameCardId> cards,
        Player playToField,
        Location? location = null,
        int? overrideCost = null) =>
        new(AbilityStepKind.Play, [.. cards], [], overrideCost, PlayToField: playToField, PlayLocation: location);
}
