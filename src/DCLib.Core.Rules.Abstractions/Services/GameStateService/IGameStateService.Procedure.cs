namespace DCLib.Core.Rules.Abstractions.Services.GameStateService;

using Abstractions.Types;
using Models;

public partial interface IGameStateService
{
    /// <summary>
    /// Performs a Procedure from the parameters it is given, instead of from a registered Procedure ability. An effect uses it to perform
    /// a Procedure differently from the one its card registers, such as Blast DNA Digivolution performing a DNA Digivolution with a card
    /// from the hand.
    /// </summary>
    /// <param name="performingPlayer">The player that will be executing said procedure.</param>
    /// <param name="handler">The card that the procedure belongs to and we're executing from.</param>
    /// <param name="procedureType">The type of the procedure, is a Triggered Event.</param>
    /// <param name="procedureReasonType">The sub-type of the procedure, that provides additional reasons through the event.</param>
    /// <param name="targetCards">The cards that we're affecting.</param>
    /// <param name="targetCharacters">The characters that we're affecting.</param>
    /// <param name="skipRequirements">If we're skipping any target conditions.</param>
    /// <param name="overrideCost">If we're replacing the memory cost.</param>
    /// <param name="cancellationToken">A cancellation token to observe.</param>
    /// <returns></returns>
    public Task<bool> PerformProcedure(Player performingPlayer,
        GameCardId handler,
        TriggerEvent procedureType,
        Reason procedureReasonType,
        IEnumerable<GameCardId>? targetCards = null,
        IEnumerable<GameCharacterId>? targetCharacters = null,
        bool skipRequirements = false,
        int? overrideCost = null,
        CancellationToken cancellationToken = default);
}
