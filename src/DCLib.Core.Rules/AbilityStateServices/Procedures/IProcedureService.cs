namespace DCLib.Core.Rules.AbilityStateServices.Procedures;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;

/// <summary>
/// Query service for Procedures: abilities (<see cref="AbilityType.Procedure"/>) registered to a card that perform an action from that card
/// against zero or more targets, such as Digivolving, DNA Digivolving, Linking, or using an Option.
/// </summary>
/// <remarks>
/// <para>
/// A Procedure is identified by the card that handles it, the <see cref="TriggerEvent"/> it raises (<see cref="Ability.Event"/>), and its
/// reason modifier (<see cref="Ability.ReasonModifier"/>), such as <see cref="Reason.DnaDigivolve"/>. Anything that asks "which Procedure?" does so with that triple.
/// </para>
/// <para>
/// The service only answers questions. Performing a Procedure (paying the cost, running the operation, raising the event) is done
/// by the procedure action service.
/// </para>
/// <para>
/// <b>Which parts of a Procedure are checked:</b> the location of the handler card is only checked for <see cref="GetAvailableProcedures"/>, because
/// the location only decides where a player can start it from in an open game state. An effect can perform a Procedure from anywhere,
/// so every other method ignores it. Likewise the <see cref="Ability.Condition"/> is evaluated by <see cref="IsActive"/> and the
/// <see cref="Ability.Target"/> function by the target checks. The <see cref="Ability.Activation"/> condition is evaluated only when
/// Procedures are looked up against existing targets (<see cref="GetProceduresOnExistingTargets"/> and
/// <see cref="CanProcedureOnExistingTargets"/>), never for manual actions.
/// </para>
/// </remarks>
internal interface IProcedureService
{
    /// <summary>
    /// Determines whether the memory cost of a procedure can be paid.
    /// </summary>
    /// <param name="registeredAbility">The procedure that we're checking for.</param>
    /// <returns>If the player was able to pay the memory cost.</returns>
    public bool CanPayMemoryCost(RegisteredAbility registeredAbility);

    /// <summary>
    /// Determines whether a card can perform a procedure of the given type against at least one valid target character
    /// (or against no target, if the procedure doesn't have a target function).
    /// </summary>
    /// <remarks>
    /// <para>
    /// A procedure is considered when it is registered to <paramref name="card"/> for <paramref name="procedureType"/>, its reason modifier
    /// includes <paramref name="procedureSubType"/>, and (because of <paramref name="executingPlayer"/>) it is handled by that player.
    /// It must then be active (<see cref="IsActive"/>, evaluated with <paramref name="reasonAbility"/> as the reason), have a character in its target
    /// location that satisfies its target function (the target function is given no card and no reason ability), and have a payable cost.
    /// </para>
    /// <para>
    /// Only target characters are searched. Target cards are not, which is a known gap that is marked as a TODO in the implementation.
    /// </para>
    /// </remarks>
    /// <param name="executingPlayer">The player performing the procedure. Procedures handled by another player are ignored.</param>
    /// <param name="card">The card whose procedure abilities are checked.</param>
    /// <param name="procedureType">The trigger event the procedure raises (e.g. a digivolve or link event).</param>
    /// <param name="procedureSubType">The reason modifier the procedure must be registered with (e.g. <see cref="Reason.DnaDigivolve"/>).</param>
    /// <param name="reasonAbility">The ability causing the procedure, if an effect is performing it. It supplies the reason ability and reason player the condition sees.</param>
    /// <param name="overrideCost">If given, this memory cost is checked instead of the cost the procedure calculates for itself.</param>
    /// <returns>
    /// <c>true</c> if the card has a matching procedure that is active, has a valid target (when one is required), and whose cost can be paid;
    /// otherwise <c>false</c>.
    /// </returns>
    public bool CanProcedureOnAny(
        Player executingPlayer,
        GameCard card,
        TriggerEvent procedureType,
        Reason procedureSubType,
        RegisteredAbility? reasonAbility = null,
        int? overrideCost = null);

    /// <summary>
    /// Determines whether a card has a procedure it can perform against the targets that have already been chosen.
    /// </summary>
    /// <remarks>
    /// This is <see cref="GetProceduresOnExistingTargets"/> reduced to whether there is at least one procedure.
    /// </remarks>
    /// <param name="handler">The card whose procedure abilities are checked.</param>
    /// <param name="eventProperties">
    /// Describes the procedure being performed. Its trigger event and event reason say which procedure to look for, its target player
    /// is the performing player, and its target cards and target characters are the existing targets.
    /// </param>
    /// <param name="skipRequirements">
    /// When <c>true</c>, the activation condition and the target checks are skipped, and only the procedure's type, condition and cost are verified.
    /// </param>
    /// <param name="overrideCost">If given, this memory cost is checked instead of the cost the procedure calculates for itself.</param>
    /// <returns><c>true</c> if at least one procedure can be performed on the existing targets; otherwise <c>false</c>.</returns>
    public bool CanProcedureOnExistingTargets(GameCardId handler, EventProperties eventProperties, bool skipRequirements, int? overrideCost = null);

    /// <summary>
    /// Gets every procedure action currently available to be performed manually.
    /// </summary>
    /// <param name="player">The player performing the procedure.</param>
    /// <returns>
    /// One <see cref="ProcedureCardAction"/> per valid ability and target pair. Only abilities that player handles, whose handler is in a valid
    /// location, which are active, and whose memory cost can be paid are included. Abilities without a target function
    /// produce a single action with no target character.
    /// </returns>
    public IEnumerable<ProcedureCardAction> GetAvailableProcedures(Player player);

    /// <summary>
    /// Gets the procedures of a card that can be performed against the targets that have already been chosen.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A procedure is returned when all of these hold (unless <paramref name="skipRequirements"/> removes the check):
    /// </para>
    /// <list type="number">
    /// <item><description>It is registered to <paramref name="handler"/>, raises the event in <paramref name="eventProperties"/>, and its reason modifier exactly matches <paramref name="procedureSubtype"/>.</description></item>
    /// <item><description>It is handled by <see cref="EventProperties.TargetPlayer"/>, if that is set.</description></item>
    /// <item><description>It is active (<see cref="IsActive"/>), evaluated with <paramref name="eventProperties"/>.</description></item>
    /// <item><description>Its activation condition is satisfied, evaluated with <paramref name="eventProperties"/>. Skipped by <paramref name="skipRequirements"/>.</description></item>
    /// <item><description>Its memory cost can be paid (<see cref="IsSatisfyCost"/>).</description></item>
    /// <item><description>Its target function accepts every target card and every target character in <paramref name="eventProperties"/>. Skipped by <paramref name="skipRequirements"/>, and passes if no targets have been chosen yet.</description></item>
    /// </list>
    /// </remarks>
    /// <param name="handler">The card whose procedure abilities are checked.</param>
    /// <param name="procedureSubtype">The exact reason modifier used to identify the procedure.</param>
    /// <param name="eventProperties">
    /// Describes the procedure being performed: the trigger event and full event context, the performing player (target player), and the existing target cards and characters.
    /// </param>
    /// <param name="skipRequirements">When <c>true</c>, the activation condition and the target checks are skipped.</param>
    /// <param name="overrideCost">If given, this memory cost is checked instead of the cost the procedure calculates for itself.</param>
    /// <returns>The procedures that match. More than one means the player has to choose which to perform.</returns>
    public IEnumerable<RegisteredAbility> GetProceduresOnExistingTargets(
        GameCardId handler,
        Reason procedureSubtype,
        EventProperties eventProperties,
        bool skipRequirements,
        int? overrideCost = null);

    /// <summary>
    /// Determines whether a procedure ability is currently active.
    /// </summary>
    /// <param name="ability">The ability to check.</param>
    /// <param name="eventProperties">Optional event context used when evaluating the ability's condition.</param>
    /// <returns>
    /// <c>true</c> if the ability is a procedure registered to a card and its condition is satisfied;
    /// otherwise <c>false</c>. The location of the card is never checked.
    /// </returns>
    public bool IsActive(RegisteredAbility ability, EventProperties? eventProperties = null);
    
    /// <summary>
    /// Determines whether a procedure's activation condition is satisfied for the procedure being performed.
    /// </summary>
    /// <remarks>
    /// <para>
    /// The activation condition (<see cref="Ability.Activation"/>) is separate from the ability's condition (<see cref="Ability.Condition"/>, checked by
    /// <see cref="IsActive"/>). It is not checked or used when a player starts a procedure from an open game state. It is only checked when
    /// an effect or the engine is performing a procedure, so it is where checks that depend on the reason belong, such as checks on the ability that
    /// is performing the procedure or on the targets it was given.
    /// </para>
    /// <para>
    /// It is evaluated with the handler's player and the target cards, target characters, target player, trigger event and reason ability from
    /// <paramref name="properties"/>, and with the reason player that <paramref name="properties"/> resolves to.
    /// </para>
    /// </remarks>
    /// <param name="ability">The procedure whose activation condition is checked.</param>
    /// <param name="properties">
    /// The event context of the procedure being performed. If <c>null</c>, the condition is evaluated with no targets, no trigger event,
    /// no reason ability and no reason player.
    /// </param>
    /// <returns>
    /// <c>true</c> if the procedure has no activation condition, or its activation condition is satisfied; otherwise <c>false</c>.
    /// </returns>
    public bool IsSatisfyActivationCondition(RegisteredAbility ability, EventProperties? properties);

    /// <summary>
    /// Determines whether the memory cost of a procedure can be paid by the player that handles it.
    /// </summary>
    /// <param name="ability">The procedure to check. A procedure without a value (cost) is never valid.</param>
    /// <param name="overrideCost">If given, this cost is checked instead of the cost the procedure calculates for itself.</param>
    /// <returns><c>true</c> if the cost can be paid; otherwise <c>false</c>.</returns>
    public bool IsSatisfyCost(RegisteredAbility ability, int? overrideCost = null);

    /// <summary>
    /// Checks only the target function of a card's procedures against a single target. It is a re-check of a target, such as the Link rules
    /// check, and it can be called by the scripting engine to ask whether only the target is satisfied.
    /// </summary>
    /// <remarks>
    /// The cost, location, target location and condition are all skipped, and the target function is given no reason ability.
    /// The procedures are those registered to <paramref name="handler"/> for the trigger event whose reason modifier includes
    /// <paramref name="procedureSubtype"/>, for any player.
    /// </remarks>
    /// <param name="handler">The card whose procedure abilities are checked.</param>
    /// <param name="procedureType">The trigger event the procedure raises.</param>
    /// <param name="procedureSubtype">The reason modifier the procedure must be registered with.</param>
    /// <param name="targetCard">The target card to check, or <c>null</c> to check a target character.</param>
    /// <param name="targetCharacter">The target character to check, or <c>null</c> to check a target card.</param>
    /// <returns><c>true</c> if any of those procedures accepts the target (or has no target function); otherwise <c>false</c>.</returns>
    public bool IsValidTarget(
        GameCardId handler,
        TriggerEvent procedureType,
        Reason procedureSubtype,
        GameCardId? targetCard,
        GameCharacterId? targetCharacter);
}