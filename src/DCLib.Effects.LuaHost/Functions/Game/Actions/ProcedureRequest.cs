namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;

/// <summary>The Lua table fields every Game.PerformProcedure style function reads.</summary>
internal record ProcedureTable
{
    [LuaTableField("player", typeof(ILuaConverter<int>))]
    public int Player { get; init; }

    [LuaTableField("handler")] 
    public GameCardId Handler { get; init; }

    [LuaTableField("trigger", typeof(ILuaConverter<int>), false)]
    public TriggerEvent? Trigger { get; init; }

    [LuaTableField("reason", typeof(ILuaConverter<int>), false)]
    public Reason? Reason { get; init; }

    [LuaTableField("override_cost", typeof(ILuaConverter<int>), false)]
    public int? OverrideCost { get; init; }
}

/// <summary>The decoded request to perform a Procedure.</summary>
internal record ProcedureRequest(
    Player Player,
    GameCardId Handler,
    TriggerEvent Trigger,
    Reason Reason,
    IReadOnlyList<GameCardId> Cards,
    IReadOnlyList<GameCharacterId> Characters,
    bool SkipRequirements,
    int? OverrideCost);
