namespace DCLib.Effects.LuaHost.Functions.Card;

using NuLua;

internal sealed class CardScriptRegistry
{
    private readonly Dictionary<string, LuaFunction> definitions = new(StringComparer.Ordinal);

    public void Register(string cardNumber, LuaFunction definition)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(cardNumber);
        ArgumentNullException.ThrowIfNull(definition);
        definitions[cardNumber] = definition;
    }

    public bool TryGetDefinition(string cardNumber, out LuaFunction definition) =>
        definitions.TryGetValue(cardNumber, out definition!);
}
