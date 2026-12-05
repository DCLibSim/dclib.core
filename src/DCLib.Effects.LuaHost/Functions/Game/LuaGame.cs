namespace DCLib.Effects.LuaHost.Functions.Game;

using DCLib.Effects.LuaHost.Builder;
using Flags;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Game.Actions;
using DCLib.Effects.LuaHost.Functions.Game.Conditions;
using DCLib.Effects.LuaHost.Functions.Game.Fields;
using DCLib.Effects.LuaHost.Functions.Game.Properties;

/// <summary>
/// The <c>Game</c> table: engine actions and queries that card scripts call, each mapped to one
/// <see cref="IGameStateService"/> member. Functions that can open an interrupt window or prompt a player are async.
/// </summary>
internal static class LuaGame
{
    public static LuaStateBuilder<TState> RegisterGameTable<TState>(this LuaStateBuilder<TState> builder)
        where TState : ILuaState<TState>
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.CreateTable("Game")
            .CreateFunction<GetMatchingCharactersFunction, GetMatchingCharactersFunction.Request>("GetMatchingCharacters")
            .CreateFunction<GetMatchingCardsFunction, GetMatchingCardsFunction.Request>("GetMatchingCards")
            .CreateFunction<GetAbilitiesForHandlerWithKeywordFunction, GetAbilitiesForHandlerWithKeywordFunction.Request>("GetAbilitiesForHandlerWithKeyword")
            .CreateFunction<GetAbilitiesForHandlerWithKeywordActionFunction, GetAbilitiesForHandlerWithKeywordActionFunction.Request>("GetAbilitiesForHandlerWithKeywordAction")
            .CreateFunction<GetAbilitiesForHandlerWithTimingFunction, GetAbilitiesForHandlerWithTimingFunction.Request>("GetAbilitiesForHandlerWithTiming")
            .CreateFunction<IsHasAbilitiesWithKeywordActionFunction, IsHasAbilitiesWithKeywordActionFunction.Request>("IsHasAbilitiesWithKeywordAction")
            .CreateFunction<IsExistingMatchingCharacterFunction, IsExistingMatchingCharacterFunction.Request>("IsExistingMatchingCharacter")
            .CreateFunction<PreventDeletionFunction, PreventDeletionFunction.Request>("PreventDeletion")
            .CreateFunction<CanPayCostFunction, CanPayCostFunction.Request>("CanPayCost")
            .CreateFunction<GetMemoryFunction, GetMemoryFunction.Request>("GetMemory")
            .CreateFunction<GetReducedPaidCostFunction, GetReducedPaidCostFunction.Request>("GetReducedPaidCost")
            .CreateFunction<ReducePaidCostFunction, ReducePaidCostFunction.Request>("ReducePaidCost")
            .CreateFunction<SuspendFunction, SuspendFunction.Request>("Suspend")
            .CreateFunction<RevealCardsFunction, RevealCardsFunction.Request>("RevealCards")
            .CreateFunction<UnrevealCardsFunction, UnrevealCardsFunction.Request>("UnrevealCards")
            .CreateFunction<RegisterFlagFunction, RegisterFlagRequest>("RegisterFlag")
            .CreateFunction<GetFlagFunction, GetFlagRequest>("GetFlag")
            .CreateAsyncFunction<SelectMatchingCharacterFunction, SelectMatchingCharacterFunction.Request>("SelectMatchingCharacter")
            .CreateAsyncFunction<SelectCardsFunction, SelectCardsFunction.Request>("SelectCards")
            .CreateAsyncFunction<SelectMatchingCardFunction, SelectMatchingCardFunction.Request>("SelectMatchingCard")
            .CreateAsyncFunction<DeleteFunction, DeleteFunction.Request>("Delete")
            .CreateAsyncFunction<AddSecurityFunction, AddSecurityFunction.Request>("AddSecurity")
            .CreateAsyncFunction<LoadScriptFunction, LoadScriptFunction.Request>("LoadScript")
            .CreateAsyncFunction<DrawCardsFunction, DrawCardsFunction.Request>("DrawCards")
            .CreateFunction<CreateCharacterFunction, CreateCharacterFunction.Request>("CreateCharacter")
            .CreateAsyncFunction<PerformProcedureFunction, ProcedureRequest>("PerformProcedure")
            .CreateAsyncFunction<DnaDigivolveFunction, ProcedureRequest>("DNADigivolve")
            .CreateAsyncFunction<RaiseEventFunction, RaiseEventFunction.Request>("RaiseEvent");
        return builder;
    }
}
