namespace DCLib.Core.Rules.GameplayServices.Procedure;

using Abstractions.Delegates;
using Abstractions.Models;
using Abstractions.Types;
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

    /// <summary>
    /// Performs a Procedure from the parameters it is given, instead of from a registered Procedure ability. It is for an effect that
    /// performs a Procedure differently from the one the card registers (such as Blast DNA Digivolution performing a DNA Digivolution).
    /// It pays the cost, runs the operation, and if the operation succeeds, raises <paramref name="trigger"/> with <paramref name="reason"/>,
    /// as a registered Procedure does.
    /// </summary>
    /// <param name="ability">The ability that is performing it. It is the reason ability, and its handler's controller is the player who performs
    /// it, pays the cost, and is the target player. It is also passed to the operation as its ability.</param>
    /// <param name="handler">The card the Procedure is for. It is a target of the event.</param>
    /// <param name="targetCards">The cards the Procedure is for, passed to the operation (and, with the handler, the targets of the event).</param>
    /// <param name="targetCharacters">The characters the Procedure is for, passed to the operation and the event.</param>
    /// <param name="payCost">Whether to pay the ability's cost (the value of <paramref name="ability"/>), or to pay nothing at all.</param>
    /// <param name="operation">What the Procedure does. A result above 0 means it succeeded.</param>
    /// <param name="trigger">The event to raise when it succeeds.</param>
    /// <param name="reason">The reason of that event.</param>
    /// <returns>True if the Procedure succeeded. False, with nothing paid, if the cost cannot be paid, or false if the operation did not succeed.</returns>
    public Task<bool> PerformProcedure(
        AbilityId ability,
        GameCardId handler,
        IEnumerable<GameCardId> targetCards,
        IEnumerable<GameCharacterId> targetCharacters,
        bool payCost,
        OperationFunc operation,
        TriggerEvent trigger,
        Reason reason);
}