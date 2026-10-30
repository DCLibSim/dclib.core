namespace DCLib.Core.Rules.Abstractions.Exceptions;

using System.Runtime.CompilerServices;

/// <summary>
/// Represents an invalid game state encountered during game rule processing.
/// Thrown when the repository's action is not providing a value that is expected.
/// </summary>
public sealed class InvalidGameStateException : Exception
{
    /// <summary>
    /// Represents an invalid game state encountered during game rule processing.
    /// Thrown when the repository's action is not providing a value that is expected.
    /// </summary>
    /// <param name="message">A message describing the invalid game state.</param>
    /// <param name="propertyName">The name of the property associated with the invalid game state.</param>
    public InvalidGameStateException(string message, [CallerMemberName] string propertyName = "") : base(message)
    {
        PropertyName = propertyName;
    }

    /// <summary>
    /// Gets or sets the name of the property associated with the invalid game state.
    /// </summary>
    public string PropertyName { get; set; }
    //
    // /// <summary>
    // /// Creates an <see cref="InvalidGameStateException"/> associated with a method call.
    // /// </summary>
    // /// <typeparam name="T">The type containing the method.</typeparam>
    // /// <typeparam name="TValue">The return type of the method.</typeparam>
    // /// <param name="propertyExpression">An expression identifying the method associated with the invalid game state.</param>
    // /// <param name="message">A message describing the invalid game state.</param>
    // /// <returns>An exception containing the fully qualified method name and the specified message.</returns>
    // /// <exception cref="ArgumentException">The expression does not represent a method call.</exception>
    // public static InvalidGameStateException Create<T, TValue>(Expression<Func<T, TValue>> propertyExpression, string message)
    // {
    //     var body = propertyExpression.Body;
    //
    //     // Unwrap if it's a value type conversion (boxing ints, bools, etc.)
    //     if (body is UnaryExpression { NodeType: ExpressionType.Convert, Operand: var operand })
    //     {
    //         body = operand;
    //     }
    //
    //     if (body is not MemberExpression m)
    //     {
    //         throw new ArgumentException("Expression must be a property or field access.", nameof(propertyExpression));
    //     }
    //
    //     var propName = $"{m.Member.DeclaringType?.Name}.{m.Member.Name}";
    //     return new InvalidGameStateException(propName, message);
    //
    // }
}