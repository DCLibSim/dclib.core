namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using Abstractions.Types;
using Delegates;
using Models;

public partial interface IGameStateService
{
    /// <summary>
    /// Performs a Procedure from the parameters it is given, instead of from a registered Procedure ability. An effect uses it to perform
    /// a Procedure differently from the one its card registers, such as Blast DNA Digivolution performing a DNA Digivolution with a card
    /// from the hand.
    /// </summary>
    /// <remarks>
    /// Like a registered Procedure, it pays the cost, runs the operation, and raises the event with the reason once the operation succeeds.
    /// </remarks>
    /// <param name="performingPlayer"></param>
    /// <param name="handler">The card the Procedure is for. It is a target of the event.</param>
    /// <param name="procedureType"></param>
    /// <param name="procedureReasonType"></param>
    /// <param name="targetCards">The cards the Procedure is for, passed to the operation (and, with the handler, the targets of the event).</param>
    /// <param name="targetCharacters">The characters the Procedure is for, passed to the operation and the event.</param>
    /// <param name="payCost">Whether to pay the ability's cost (the value of <paramref name="ability"/>), or to pay nothing at all.</param>
    /// <param name="cancellationToken"></param>
    /// <param name="ability">The ability that is performing it. It is the reason ability, and its handler's controller is the player who performs
    /// it, pays the cost, and is the target player. It is also passed to the operation as its ability.</param>
    /// <param name="operation">What the Procedure does. A result above 0 means it succeeded.</param>
    /// <param name="trigger">The event to raise when it succeeds.</param>
    /// <param name="reason">The reason of that event.</param>
    /// <returns>True if the Procedure succeeded. False if the cost cannot be paid (nothing is paid) or the operation did not succeed.</returns>
    public Task<bool> PerformProcedure(Player performingPlayer,
        GameCardId handler,
        TriggerEvent procedureType,
        Reason procedureReasonType,
        IEnumerable<GameCardId>? targetCards = null,
        IEnumerable<GameCharacterId>? targetCharacters = null,
        bool payCost = true,
        CancellationToken cancellationToken = default);
}
