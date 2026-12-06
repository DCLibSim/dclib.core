namespace DCLib.Effects.LuaHost.Exceptions;

using NuLua;

/// <summary>
/// A Lua value could not be converted to the DCLib type <typeparamref name="TValue"/>.
/// </summary>
/// <typeparam name="TValue">The DCLib type the Lua value was being converted to.</typeparam>
public class InvalidLuaDataTypeException<TValue> : Exception
{
    /// <summary>
    /// Creates the exception for a Lua value whose type cannot be converted to <typeparamref name="TValue"/>.
    /// </summary>
    /// <param name="value">The Lua value that could not be converted.</param>
    public InvalidLuaDataTypeException(LuaValue value) : base($"DCLib Type {typeof(TValue)} could not be converted from Lua {value.Type}.")
    {
    }

    /// <summary>
    /// Creates the exception with a custom message.
    /// </summary>
    /// <param name="message">The message that describes the conversion failure.</param>
    public InvalidLuaDataTypeException(string message) : base(message)
    {
        
    }
}