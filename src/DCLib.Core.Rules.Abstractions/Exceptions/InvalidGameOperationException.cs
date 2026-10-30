namespace DCLib.Core.Rules.Abstractions.Exceptions;

using System.Runtime.CompilerServices;

/// <summary>
/// Represents an invalid game operation that cannot be performed under the current game rules or state.
/// Thrown when a service's action could not be done.
/// </summary>
public sealed class InvalidGameOperationException : Exception
{
    /// <summary>
    /// Represents an invalid game operation that cannot be performed under the current game rules or state.
    /// Thrown when a service's action could not be done.
    /// </summary>
    /// <param name="message">A message describing why the game operation is invalid.</param>
    /// <param name="actionName">The name of the action that could not be performed.</param>
    public InvalidGameOperationException(string message, [CallerMemberName] string actionName = "") : base(message)
    {
        ActionName = actionName;
    }

    /// <summary>
    /// Gets or sets the name of the action that could not be performed.
    /// </summary>
    public string ActionName { get; set; }
    
}