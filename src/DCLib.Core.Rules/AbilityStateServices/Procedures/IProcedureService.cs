namespace DCLib.Core.Rules.AbilityStateServices.Procedures;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.AbilityService.Models;
using DCLib.Core.Rules.Abstractions.Services.GameMessageService.Types;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Core.Rules.Models;

/// <summary>
/// Query and execution service for procedures: manual actions performed from a card against an
/// optional target character, such as Digivolving, Linking, or using an Option.
/// </summary>
internal interface IProcedureService
{
    /// <summary>
    /// Determines whether the memory cost of a procedure can be paid.
    /// </summary>
    /// <param name="registeredAbility">The procedure that we're checking for.</param>
    /// <returns>If the player was able to pay the memory cost.</returns>
    public bool CanPayMemoryCost(RegisteredAbility registeredAbility);
    
    /// <summary>
    /// Determines whether a card can perform a procedure of the given type against at least one
    /// valid target (or against no target, if the procedure doesn't require one).
    /// </summary>
    /// <param name="card">The card whose procedure abilities are checked.</param>
    /// <param name="procedureType">The type of procedure event to look for (e.g. a digivolve or link event).</param>
    /// <param name="reasonModifier">The reason the procedure must be registered with. Defaults to <see cref="Reason.None"/>.</param>
    /// <param name="reasonAbility">The ability causing the procedure, if any.</param>
    /// <param name="calculateCost">If the memory cost of the procedure should be checked against.</param>
    /// <returns>
    /// <c>true</c> if the card has a matching procedure ability that is active, has a valid target
    /// (when one is required), and whose cost the handler's player can pay; otherwise <c>false</c>.
    /// </returns>
    public bool CanProcedureOnAny(GameCard card, TriggerEvent procedureType, Reason reasonModifier = Reason.None, RegisteredAbility? reasonAbility = null,
        bool calculateCost = true);

    /// <summary>
    /// Determines whether a card can perform a procedure of the given type against a specific character.
    /// </summary>
    /// <param name="card">The card whose procedure abilities are checked.</param>
    /// <param name="character">The character the procedure would be performed on.</param>
    /// <param name="procedureType">The type of procedure event to look for (e.g. a digivolve or link event).</param>
    /// <param name="reasonModifier">The reason the procedure must be registered with. Defaults to <see cref="Reason.None"/>.</param>
    /// <param name="reasonAbility">The ability causing the procedure, if any.</param>
    /// <param name="calculateCost">If the memory cost of the procedure should be checked against.</param>
    /// <returns>
    /// <c>true</c> if the card has a matching procedure ability that is active, accepts
    /// <paramref name="character"/> as a target, and whose cost the handler's player can pay; otherwise <c>false</c>.
    /// </returns>
    public bool CanProcedureOnTarget(GameCard card, GameCharacter character, TriggerEvent procedureType, Reason reasonModifier = Reason.None,
        RegisteredAbility? reasonAbility = null, bool calculateCost = true);

    /// <summary>
    /// Gets every procedure action currently available to be performed manually.
    /// </summary>
    /// <param name="player">The player performing the procedure.</param>
    /// <returns>
    /// One <see cref="ProcedureCardAction"/> per valid ability and target pair. Only abilities whose handler is in a valid
    /// location, which are active, and whose memory cost can be paid are included. Abilities without a target
    /// produce a single action with no target character.
    /// </returns>
    public IEnumerable<ProcedureCardAction> GetAvailableProcedures(Player player);

    /// <summary>
    /// Determines whether a procedure ability is currently active.
    /// </summary>
    /// <param name="ability">The ability to check.</param>
    /// <param name="eventProperties">Optional event context used when evaluating the ability's condition.</param>
    /// <returns>
    /// <c>true</c> if the ability is a procedure registered to a card and its condition is satisfied;
    /// otherwise <c>false</c>.
    /// </returns>
    public bool IsActive(RegisteredAbility ability, EventProperties? eventProperties = null);
    
    /// <summary>
    /// Checks that a card can link to, or continue to be linked to a character.
    /// </summary>
    /// <param name="gameCard">The card that is linked.</param>
    /// <param name="gameCharacter">The character it is linked to, or linking to.</param>
    /// <returns></returns>
    public bool IsValidLinkTarget(GameCard gameCard, GameCharacter gameCharacter);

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
    /// <remarks>
    /// Does nothing if the ability has no operation or cost definition, or if <paramref name="targetCharacter"/> does not
    /// satisfy the ability's target requirement. Triggered abilities are only queued if the operation
    /// returns a positive result.
    /// </remarks>
    public void PerformProcedure(RegisteredAbility ability, GameCharacterId? targetCharacter, bool payCost = true);
}