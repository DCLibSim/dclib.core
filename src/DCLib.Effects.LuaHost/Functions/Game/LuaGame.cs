namespace DCLib.Effects.LuaHost.Functions.Game;

using DCLib.Effects.LuaHost.Builder;
using NuLua;
using DCLib.Effects.LuaHost.Functions.Game.Actions;
using DCLib.Effects.LuaHost.Functions.Game.Conditions;
using DCLib.Effects.LuaHost.Functions.Game.Properties;
using Handler;

/// <summary>
/// The <c>Game</c> table: engine actions and queries that card scripts call, each mapped to one
/// <see cref="DCLib.Core.Rules.Abstractions.Services.GameStateService.IGameStateService"/> member. Functions that can open an interrupt window or prompt a player are async.
/// </summary>
internal static class LuaGame
{
    public static LuaStateBuilder<TState> RegisterGameTable<TState>(this LuaStateBuilder<TState> builder)
        where TState : ILuaState<TState>
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.CreateTable("Game")
            .CreateAsyncFunction<ActivateAbilityFunction, ActivateAbilityFunction.Request>("ActivateAbility")
            .CreateFunction<GetMatchingCharactersFunction, GetMatchingCharactersFunction.Request>("GetMatchingCharacters")
            .CreateFunction<GetMatchingCardsFunction, GetMatchingCardsFunction.Request>("GetMatchingCards")
            .CreateFunction<IsHasAbilitiesWithKeywordActionFunction, IsHasAbilitiesWithKeywordActionFunction.Request>("IsHasAbilitiesWithKeywordAction")
            .CreateFunction<IsExistingMatchingCharacterFunction, IsExistingMatchingCharacterFunction.Request>("IsExistingMatchingCharacter")
            .CreateFunction<PreventDeletionFunction, PreventDeletionFunction.Request>("PreventDeletion")
            .CreateFunction<EnablePiercingFunction, EnablePiercingFunction.Request>("EnablePiercing")
            .CreateFunction<ChangeAttackTargetFunction, ChangeAttackTargetFunction.Request>("ChangeAttackTarget")
            .CreateFunction<CanPayCostFunction, CanPayCostFunction.Request>("CanPayCost")
            .CreateFunction<GetMemoryFunction, GetMemoryFunction.Request>("GetMemory")
            .CreateFunction<GetTurnPlayerFunction, GetTurnPlayerFunction.Request>("GetTurnPlayer")
            .CreateFunction<GetAttackingCharacterFunction, GetAttackingCharacterFunction.Request>("GetAttackingCharacter")
            .CreateFunction<GetAttackTargetFunction, GetAttackTargetFunction.Request>("GetAttackTarget")
            .CreateFunction<TrashFunction, TrashFunction.Request>("Trash")
            .CreateFunction<GainMemoryFunction, GainMemoryFunction.Request>("GainMemory")
            .CreateFunction<LoseMemoryFunction, LoseMemoryFunction.Request>("LoseMemory")
            .CreateFunction<GetReducedPaidCostFunction, GetReducedPaidCostFunction.Request>("GetReducedPaidCost")
            .CreateFunction<ReducePaidCostFunction, ReducePaidCostFunction.Request>("ReducePaidCost")
            .CreateAsyncFunction<SuspendFunction, SuspendFunction.Request>("Suspend")
            .CreateAsyncFunction<UnsuspendFunction, UnsuspendFunction.Request>("Unsuspend")
            .CreateFunction<RevealCardsFunction, RevealCardsFunction.Request>("RevealCards")
            .CreateFunction<UnrevealCardsFunction, UnrevealCardsFunction.Request>("UnrevealCards")
            .CreateAsyncFunction<SelectMatchingCharacterFunction, SelectMatchingCharacterFunction.Request>("SelectMatchingCharacter")
            .CreateAsyncFunction<SelectAbilityFunction, SelectAbilityFunction.Request>("SelectAbility")
            .CreateAsyncFunction<SelectCardsFunction, SelectCardsFunction.Request>("SelectCards")
            .CreateAsyncFunction<SelectMatchingCardFunction, SelectMatchingCardFunction.Request>("SelectMatchingCard")
            .CreateAsyncFunction<DeleteFunction, DeleteFunction.Request>("Delete")
            .CreateAsyncFunction<CharacterToHandFunction, CharacterToHandFunction.Request>("CharacterToHand")
            .CreateAsyncFunction<MoveCardToHandFunction, MoveCardToHandFunction.Request>("MoveCardToHand")
            .CreateAsyncFunction<DeclareAttackFunction, DeclareAttackFunction.Request>("DeclareAttack")
            .CreateAsyncFunction<SelectAndDeclareAttackFunction, SelectAndDeclareAttackFunction.Request>("SelectAndDeclareAttack")
            .CreateAsyncFunction<AddSecurityFunction, AddSecurityFunction.Request>("AddSecurity")
            .CreateAsyncFunction<LoadScriptFunction, LoadScriptFunction.Request>("LoadScript")
            .CreateAsyncFunction<DrawCardsFunction, DrawCardsFunction.Request>("DrawCards")
            .CreateAsyncFunction<PlayCardsFunction, PlayCardsFunction.Request>("PlayCards")
            .CreateFunction<CreateCharacterFunction, CreateCharacterFunction.Request>("CreateCharacter")
            .CreateAsyncFunction<PerformProcedureFunction, ProcedureRequest>("PerformProcedure")
            .CreateAsyncFunction<DnaDigivolveFunction, ProcedureRequest>("DNADigivolve")
            .CreateAsyncFunction<RaiseEventFunction, RaiseEventFunction.Request>("RaiseEvent")
            .RegisterHandlerFunctions();
        return builder;
    }
}
