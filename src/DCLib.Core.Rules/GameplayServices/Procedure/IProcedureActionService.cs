namespace DCLib.Core.Rules.GameplayServices.Procedure;

using Abstractions.Models;
using Abstractions.Types;
using Models;

/// <summary>
/// A service for performing procedure abilities.
/// </summary>
internal interface IProcedureActionService
{
    /// <summary>
    /// Performs a specific procedure ability against targets that have already been chosen, paying its cost
    /// and raising its event if its operation succeeds.
    /// </summary>
    /// <param name="ability">The procedure ability to perform.</param>
    /// <param name="targetCards">The cards the procedure is performed with.</param>
    /// <param name="targetCharacters">The characters the procedure is performed on.</param>
    /// <param name="overrideCost">If given, this memory cost is paid instead of the cost the procedure calculates for itself.</param>
    /// <param name="cancellationToken">Cancels the procedure.</param>
    /// <returns>
    /// <c>true</c> if the procedure succeeded and its event was raised. <c>false</c> if it could not be performed,
    /// including when its cost cannot be paid or its operation did not succeed.
    /// </returns>
    public Task<bool> PerformProcedure(
        RegisteredAbility ability,
        IEnumerable<GameCardId> targetCards,
        IEnumerable<GameCharacterId> targetCharacters,
        int? overrideCost = null,
        CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Records a procedure to be performed later as part of a merged step execution, instead of performing it now.
    /// Nothing is validated, paid or triggered by recording.
    /// </summary>
    /// <param name="ability">The procedure ability to perform when the steps are executed.</param>
    /// <param name="targetCards">The cards the procedure will be performed with.</param>
    /// <param name="targetCharacters">The characters the procedure will be performed on.</param>
    /// <param name="overrideCost">If given, this memory cost is used instead of the cost the procedure calculates for itself.</param>
    /// <exception cref="Abstractions.Exceptions.InvalidGameOperationException">No ability is currently activating to own the step.</exception>
    public void AddProcedureStep(
        RegisteredAbility ability,
        IEnumerable<GameCardId> targetCards,
        IEnumerable<GameCharacterId> targetCharacters,
        int? overrideCost = null);

    /// <summary>
    /// Finds the procedure of a card for a trigger event and reason, has the performing player choose if more than one is valid,
    /// and performs it.
    /// </summary>
    /// <param name="performingPlayer">The player performing the procedure.</param>
    /// <param name="handler">The card whose procedure is performed.</param>
    /// <param name="procedureType">The trigger event the procedure raises.</param>
    /// <param name="procedureReasonType">The reason modifier the procedure is registered with.</param>
    /// <param name="targetCards">The cards the procedure is performed with.</param>
    /// <param name="targetCharacters">The characters the procedure is performed on.</param>
    /// <param name="skipRequirements">If <c>true</c>, the activation condition and target function are not checked when finding procedures.</param>
    /// <param name="overrideCost">If given, this memory cost is used instead of the cost the procedure calculates for itself.</param>
    /// <param name="cancellationToken">Cancels the procedure.</param>
    /// <returns><c>true</c> if a procedure was found and succeeded. <c>false</c> if none was valid or chosen, or it failed.</returns>
    public Task<bool> SelectAndPerformProcedure(
        Player performingPlayer,
        GameCardId handler,
        TriggerEvent procedureType,
        Reason procedureReasonType,
        IEnumerable<GameCardId> targetCards,
        IEnumerable<GameCharacterId> targetCharacters,
        bool skipRequirements = false,
        int? overrideCost = null,
        CancellationToken cancellationToken = default);
}