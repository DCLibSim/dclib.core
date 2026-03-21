namespace DCLib.Core.Rules.Abstractions.Types;

/// <summary>
/// A key for retrieving a string
/// </summary>
/// <param name="SetId"></param>
/// <param name="Value"></param>
public record StringIdentifier(string SetId, int Value);