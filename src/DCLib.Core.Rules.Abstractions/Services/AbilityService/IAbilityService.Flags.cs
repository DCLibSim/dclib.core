namespace DCLib.Core.Rules.Abstractions.Services.AbilityService;

using Models;
using Types;

public partial interface IAbilityService
{
    /// <summary>
    /// Gets how many times an effect flag has been registered on a handler, in a group, without being reset.
    /// </summary>
    /// <param name="handler">The card, character or player the flag is registered on. A card, a character and a player are different handlers,
    /// even when they stand for the same game piece, so read a flag from the handler it was registered on.</param>
    /// <param name="group">The group (flag id) within the handler. The engine never interprets it: it is the script's own id.</param>
    /// <returns>The number of registrations, or 0 when the flag is not set.</returns>
    public int GetEffectFlag(AbilityHandler handler, uint group);

    /// <summary>
    /// Registers an effect flag on a handler, in a group. Registering the same flag again adds one to its count.
    /// </summary>
    /// <param name="handler">The card, character or player to register the flag on.</param>
    /// <param name="group">The group (flag id) within the handler.</param>
    /// <param name="resetEvent">The event that clears the flag, which clears every registration of it at once the first time the event occurs.
    /// <see cref="ResetEvent.None"/> (the default) means the flag is never reset.</param>
    /// <remarks>
    /// Flags are the only state an Event Hook ability is meant to change: they record that something happened (for example "a Digimon was
    /// deleted this turn") for other abilities to read, and are not part of the game state that is tracked and restored.
    /// </remarks>
    public void RegisterEffectFlag(AbilityHandler handler, uint group, ResetEvent resetEvent = ResetEvent.None);
}
