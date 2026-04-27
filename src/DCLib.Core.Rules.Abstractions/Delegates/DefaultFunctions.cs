namespace DCLib.Core.Rules.Abstractions.Delegates;

using System.Diagnostics.CodeAnalysis;
using Models;
using Types;

internal static class DefaultFunctions
{
    [SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "Parameters are discarded and are required to match the type.")]
    public static bool DefaultConditionFunction(
        AbilityId _a,
        Player _u,
        IEnumerable<GameCardId> _c,
        IEnumerable<GameCharacterId> _i,
        Player? _tp,
        TriggerEvent? _ev,
        AbilityId? _ra,
        Player? _rp)
    {
        return true;
    }
}
