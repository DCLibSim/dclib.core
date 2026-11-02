namespace DCLib.Core.Rules.GameplayServices.Procedure;

using Abstractions.Models;
using Models;

/// <summary>
/// A service for performing the procedure ability.
/// </summary>
internal interface IProcedureActionService
{
    /// <summary>
    /// Performs a procedure ability against an optional target, paying its cost and triggering any
    /// abilities that respond to the procedure.
    /// </summary>
    /// <param name="ability">The procedure ability to perform.</param>
    /// <param name="targetCharacter">The character to perform the procedure on, or <c>null</c> if it has no target.</param>
    /// <param name="payCost">
    /// Whether the memory cost should be paid. Pass <c>false</c> when the cost has already been paid or is being skipped.
    /// Defaults to <c>true</c>.
    /// </param>
    /// <returns>A task representing the asynchronous procedure execution.</returns>
    /// <remarks>
    /// Does nothing if the ability has no operation or cost definition, or if <paramref name="targetCharacter"/> does not
    /// satisfy the ability's target requirement. Triggered abilities are only queued if the operation
    /// returns a positive result.
    /// </remarks>
    public Task PerformProcedure(RegisteredAbility ability, GameCharacterId? targetCharacter, bool payCost = true);
}