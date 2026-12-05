namespace DCLib.Effects.LuaHost.Functions.Game.Actions;

using DCLib.Core.Rules.Abstractions.Models;
using DCLib.Core.Rules.Abstractions.Services.GameStateService;
using DCLib.Core.Rules.Abstractions.Types;
using DCLib.Effects.LuaHost.Converters.ParameterConverters;
using DCLib.Effects.LuaHost.Converters.TypeConverters;

/// <summary>
/// <c>Game.DNADigivolve({ player, handler, cards, characters, skip_requirements, override_cost })</c>: <c>Game.PerformProcedure</c> for a DNA
/// Digivolution. It is the same function with the trigger event fixed to Digivolved and the reason modifier to DNA Digivolve
/// (<c>TRIGGER_DIGIVOLVED</c> and <c>REASON_DNA_DIGIVOLVE</c>), so the script does not give them: the engine finds the card's DNA Digivolution
/// Procedure itself.
/// </summary>
internal sealed class DnaDigivolveFunction : PerformProcedureFunction
{
    public DnaDigivolveFunction(
        ILuaFuncArgumentsReader argumentsReader,
        ILuaConverter<GameCardId> cardConverter,
        ILuaConverter<IReadOnlyList<GameCardId>> cardGroupConverter,
        ILuaConverter<GameCharacterId> characterConverter,
        ILuaConverter<IReadOnlyList<GameCharacterId>> characterGroupConverter,
        IGameStateService gameStateService)
        : base(argumentsReader, cardConverter, cardGroupConverter, characterConverter, characterGroupConverter, gameStateService)
    {
    }

    protected override TriggerEvent? FixedTrigger => TriggerEvent.Digivolved;

    protected override Reason? FixedReason => Reason.DnaDigivolve;
}
