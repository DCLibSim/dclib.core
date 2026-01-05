namespace DCLib.Core.Game.Delegates;

using System.Diagnostics.CodeAnalysis;
using DCLib.Core.Data.Types;
using DCLib.Core.Game.Models;
using Types;

internal static class DefaultFunctions
{
    [SuppressMessage("Style", "IDE0060:Remove unused parameter", Justification = "Parameters are discarded and are required to match the type.")]
    public static bool DefaultConditionFunction(
        AbilityId _a,
        Player _u,
        IEnumerable<GameCardId> _c,
        IEnumerable<GameInstanceId> _i,
        Player? _tp,
        TriggerEvent? _ev,
        AbilityId? _ra,
        Player? _rp)
    {
        return true;
    }
}
