namespace DCLib.Core.Rules.Repositories.EffectFlagRepository;

using Abstractions.Services.AbilityService.Models;
using Abstractions.Types;
using Models;

/// <summary>
/// An interface for handling effect flags.
/// </summary>
internal interface IFlagRepository
{
    /// <summary>
    /// Gets the value currently assigned to a handler effect flag.
    /// </summary>
    /// <param name="handlerEffectFlag">The handler identifier for the effect flag.</param>
    /// <returns>The umber of times the effect flag has been registered without being reset.</returns>
    public int GetEffectFlag(HandlerEffectGroup handlerEffectFlag);
    
    /// <summary>
    /// Gets the value currently assigned to a global effect flag.
    /// </summary>
    /// <param name="globalEffectFlag">The group identifier for the effect flag.</param>
    /// <returns>The number of times the effect flag has been registered without being reset.</returns>
    public int GetGlobalEffectFlag(GlobalEffectGroup globalEffectFlag);
    
    /// <summary>
    /// Registers a global effect flag.
    /// </summary>
    /// <param name="handlerEffectFlag">The handler identifier for the effect flag.</param>
    /// <param name="resetInformation">The reset information to undo the effect flag.</param>
    /// <returns>If an effect flag was registered.</returns>
    public bool RegisterEffectFlag(HandlerEffectGroup handlerEffectFlag, ResetInformation? resetInformation = null);
    
    /// <summary>
    /// Registers a global effect flag.
    /// </summary>
    /// <param name="globalEffectFlag">The group identifier for the effect flag.</param>
    /// <param name="resetInformation">The reset information to undo the effect flag.</param>
    /// <returns>If an effect flag was registered.</returns>
    public bool RegisterGlobalEffectFlag(GlobalEffectGroup globalEffectFlag, ResetInformation? resetInformation = null);
    
    /// <summary>
    /// Reset the effect flags that had been registered on this event.
    /// </summary>
    /// <param name="resetEvent">The reset event that has occurred.</param>
    /// <returns>If flags had been reset as part of this turn.</returns>
    public bool ResetEffectFlags(ResetEvent resetEvent);
    
    /// <summary>
    /// Reset the effect flags that had been registered on this event, but only for a particular handler.
    /// </summary>
    /// <param name="flagHandlers">All of the handlers we want to reset for.</param>
    /// <param name="resetEvent">The reset event that has occurred.</param>
    /// <returns>If flags had been reset as part of this turn.</returns>
    public bool ResetEffectFlagsForHandlers(IEnumerable<AbilityHandler> flagHandlers, ResetEvent resetEvent);
}