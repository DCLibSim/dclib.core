namespace DCLib.Core.Rules.Repositories.EffectFlagRepository;

using Models;

/// <inheritdoc/>
internal interface IActivationCountRepository : IFlagRepository
{
    /// <summary>
    /// A method unique to activation count repository, to allow resetting of a specific handler effect group directly.
    /// </summary>
    /// <param name="group">The handler effect group to reset.</param>
    /// <returns>If it has been reset correctly.</returns>
    public bool ResetHandlerEffectGroup(HandlerEffectGroup group);
}